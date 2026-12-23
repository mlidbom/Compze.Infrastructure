using Compze.SerializedData;
using RecordedVersions = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.Versions;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>What a domain database records of its serialized data, as read at one moment: the version of each assembly whose data is at a<br/>
/// version above 0, and who migrates it, if a migration is under way or failed.</summary>
sealed class RecordedSerializedData
{
   readonly string? _migrationUnderWayBy;

   internal RecordedSerializedData(SerializedDataVersions versions, string? migrationUnderWayBy)
   {
      Versions = versions;
      _migrationUnderWayBy = migrationUnderWayBy;
   }

   ///<summary>The recorded version of each assembly that has one.</summary>
   internal SerializedDataVersions Versions { get; }

   ///<summary>Why a container refuses the database when a migration marked it and did not complete, saying to restore the backup: null when<br/>
   /// no migration is under way.</summary>
   internal string? WhyTheMarkRefusesTheDatabase =>
      _migrationUnderWayBy is {} migrator
         ? $"The domain database is marked as being migrated, by {migrator}: that migration of its serialized data did not complete, and left the database partly migrated. " +
           "Restore the backup taken before the migration, correct what the migration's failure said, and run the migration again."
         : null;

   ///<summary>Throws <see cref="WhyTheMarkRefusesTheDatabase"/>, when a migration marked the database and did not complete.</summary>
   internal void AssertNoMigrationIsUnderWay()
   {
      if(WhyTheMarkRefusesTheDatabase is {} refusal) throw new InvalidOperationException(refusal);
   }

   ///<summary>Throws when the database records a version of an assembly that <paramref name="build"/> doesn't have in its type map, with a<br/>
   /// message that says what to do. The record can't tell why the assembly is missing: by mistake, or because it was renamed or removed,<br/>
   /// or because a later build has used the database.</summary>
   ///<remarks>Only a migration requires every recorded assembly. An endpoint maps the types of its own, and shares its database with<br/>
   /// endpoints that map others.</remarks>
   internal void AssertTheBuildHasEveryRecordedAssembly(SerializedDataOfTheBuild build)
   {
      var missing = Versions.ByAssemblyName.Where(it => !build.AssemblyNames.Contains(it.Key)).ToList();
      if(missing.Count == 0) return;

      throw new InvalidOperationException(
         $"""
          The domain database records serialized data of assemblies that are not in this container's type map: {string.Join("; ", missing.Select(it => $"{it.Key}, at version {it.Value}"))}. A sane migration is impossible without them. For each of them:
          - If the application still has the assembly, add it to the type map of the container that migrates.
          - If a later build of the application has used this database, run that build, or restore the backup from before it.
          - If the assembly was renamed, rename its record: {StatementForEach(it => $"UPDATE {RecordedVersions.TableName} SET {RecordedVersions.AssemblyName} = '<its new name>' WHERE {RecordedVersions.AssemblyName} = '{it}'")}
          - If it is obsolete, and nothing of its types is stored any more, remove its record: {StatementForEach(it => $"DELETE FROM {RecordedVersions.TableName} WHERE {RecordedVersions.AssemblyName} = '{it}'")}
          """);

      string StatementForEach(Func<string, string> statement) => string.Join("; ", missing.Select(it => statement(it.Key)));
   }

   ///<summary>The assemblies that <paramref name="build"/> declares at a version above 0 and that the database records no version of.</summary>
   internal IReadOnlyList<string> UnrecordedOf(SerializedDataOfTheBuild build) =>
      [..build.Versions.ByAssemblyName.Keys.Where(assemblyName => !Versions.ByAssemblyName.ContainsKey(assemblyName))];

   ///<summary>The versions the database is at, compared with those <paramref name="build"/> declares. An assembly that has a version<br/>
   /// recorded is at it. One that hasn't is at 0 if <paramref name="unrecordedAreAtZero"/>, as when the database contains stored data, and<br/>
   /// else at the build's version, which the database records once it is used.</summary>
   internal DatabaseVersions ComparedWith(SerializedDataOfTheBuild build, bool unrecordedAreAtZero)
   {
      return new DatabaseVersions(SerializedDataVersions.From(build.AssemblyNames.Select(assemblyName => KeyValuePair.Create(assemblyName, GetVersion(assemblyName)))), build);

      int GetVersion(string assemblyName) =>
         Versions.ByAssemblyName.TryGetValue(assemblyName, out var recorded) ? recorded
       : unrecordedAreAtZero                                                 ? 0
                                                                               : build.Versions.ByAssemblyName.GetValueOrDefault(assemblyName);
   }
}

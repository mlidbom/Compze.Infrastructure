using Compze.SerializedData;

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

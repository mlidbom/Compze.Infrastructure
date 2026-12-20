using Compze.SerializedData;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>The versions a domain database is at of the assemblies that a container's build declares, compared with the build's: which<br/>
/// assemblies the database has at an earlier version, which at a later one, and what a container or a migration says of them.</summary>
sealed class DatabaseVersions
{
   readonly SerializedDataOfTheBuild _build;
   readonly IReadOnlyList<string> _behind;
   readonly IReadOnlyList<string> _ahead;

   ///<param name="ofTheBuildsAssemblies">The version the database is at of each assembly <paramref name="build"/> declares.</param>
   ///<param name="build">What the container's build declares.</param>
   internal DatabaseVersions(SerializedDataVersions ofTheBuildsAssemblies, SerializedDataOfTheBuild build)
   {
      _build = build;
      OfTheBuildsAssemblies = ofTheBuildsAssemblies;
      _behind = [..build.AssemblyNames.Where(it => VersionIn(OfTheBuildsAssemblies, it) < VersionIn(build.Versions, it)).Order(StringComparer.Ordinal)];
      _ahead = [..build.AssemblyNames.Where(it => VersionIn(OfTheBuildsAssemblies, it) > VersionIn(build.Versions, it)).Order(StringComparer.Ordinal)];
   }

   ///<summary>The version the database is at of each assembly the build declares.</summary>
   internal SerializedDataVersions OfTheBuildsAssemblies { get; }

   ///<summary>Whether the database is at the build's version of every assembly the build declares.</summary>
   internal bool AreTheBuilds => _behind.Count == 0 && _ahead.Count == 0;

   ///<summary>Why a container of the build refuses the database, which isn't at <see cref="AreTheBuilds"/>, and what to do.</summary>
   internal string WhyAContainerRefusesTheDatabase() =>
      $"The domain database's serialized data is not at the versions that this build declares. {(_behind.Count > 0 ? Behind() : "")}{(_ahead.Count > 0 ? Ahead() : "")}".TrimEnd();

   ///<summary>Throws when the build can't migrate the database: when the database is at a later version of an assembly than the build, or<br/>
   /// at an earlier one than the build's <see cref="SerializedDataVersionAttribute.MinimumSupportedVersion"/> of it.</summary>
   internal void AssertTheBuildCanMigrateTheDatabase()
   {
      if(_ahead.Count > 0)
         throw new InvalidOperationException($"This build can't migrate the domain database's serialized data. {Ahead()}".TrimEnd());

      var belowTheMinimum = _behind.Where(it => VersionIn(OfTheBuildsAssemblies, it) < _build.MinimumSupportedVersionOf(it)).ToList();
      if(belowTheMinimum.Count > 0)
         throw new InvalidOperationException(
            $"This build can't migrate the domain database's serialized data: {string.Join("; ", belowTheMinimum.Select(BelowTheMinimum))}. " +
            "Migrate the database with an earlier build first, one that can migrate it from the database's version.");
   }

   string Behind() =>
      $"The database is at earlier versions than the build: {string.Join("; ", _behind.Select(Describe))}. " +
      "Run the application's migration of the database first, with the application stopped and a backup of the database taken. ";

   string Ahead() =>
      $"The database is at later versions than the build: {string.Join("; ", _ahead.Select(Describe))}. " +
      "A later build has migrated the database: run that build, or restore a backup taken before its migration. ";

   string Describe(string assemblyName) =>
      $"{assemblyName} is at {VersionIn(OfTheBuildsAssemblies, assemblyName)} in the database and at {VersionIn(_build.Versions, assemblyName)} in the build";

   string BelowTheMinimum(string assemblyName) =>
      $"{assemblyName} is at {VersionIn(OfTheBuildsAssemblies, assemblyName)} in the database, below {_build.MinimumSupportedVersionOf(assemblyName)}, " +
      $"the oldest version the build can migrate it from, as its {nameof(SerializedDataVersionAttribute)}.{nameof(SerializedDataVersionAttribute.MinimumSupportedVersion)} declares";

   static int VersionIn(SerializedDataVersions versions, string assemblyName) => versions.ByAssemblyName.GetValueOrDefault(assemblyName);
}

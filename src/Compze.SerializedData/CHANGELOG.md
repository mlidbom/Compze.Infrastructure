# Changelog

All notable changes to Compze.SerializedData will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.4.0-alpha

**Breaking behavior.** `ISerializedDataMigrator.GetDatabaseVersionsAsync` and `ISerializedDataMigrator.MigrateAsync` throw
`System.InvalidOperationException` when the database records the version of an assembly that isn't in the container's type map.
Nothing in the database is changed. The message names each such assembly and says what to do:

- If the application still has the assembly, add it to the type map of the container that migrates.
- If a later build of the application has used the database, run that build, or restore the backup from before it.
- If the assembly was renamed, rename its record in the table `SerializedDataVersion`.
- If it was removed, and nothing of its types is stored any more, remove its record.

The message gives the SQL for the last two. **When a build renames or removes an assembly, include that statement in its deployment.**

Before, a migration ignored such an assembly, and `ISerializedDataMigrator.GetDatabaseVersionsAsync` returned its version too, so that
the versions never equaled the build's. Now it returns those of the assemblies in the type map. When they equal
`SerializedDataVersions.FromAssemblies(typeMap.Assemblies)`, no migration is required.

Containers of endpoints use such a database as before. Compze.Internals.Sql.SerializedData 0.84.0-alpha implements this.

## 0.3.0-alpha

- **Breaking for named arguments.** When constructing `SerializedData.SerializedDataMigrationResult`,
  change `from:` to `sourceVersions:` and `to:` to `targetVersions:`. Positional calls and compiled callers
  continue to work.
- Compze.SerializedData still has no package dependencies. If you use Compze's SQL packages,
  upgrade them to 0.83.0-alpha together with this package, Compze.Threading 0.32.0 and the
  corresponding Compze release.

## 0.2.0-alpha

**Breaking API renames.** Update callers and recompile. If you use Compze.Internals.Serialization,
upgrade it to 0.80.0-alpha or later at the same time. Earlier builds call the removed
`SerializedDataVersions.VersionOf` when applying declared changes.

- `SerializedDataVersions.VersionOf` → `SerializedDataVersions.GetVersion`.
- `SerializedDataMigrationResult.From` → `SerializedDataMigrationResult.SourceVersions`.
- `SerializedDataMigrationResult.To` → `SerializedDataMigrationResult.TargetVersions`.

- Clarified the documentation of `SerializedData.SerializedDataVersionAttribute`. The database checks the assemblies
  in the container's `ITypeMap.Assemblies`, including those whose mappers map no types.
- **`ISerializedDataMigrator` is implemented,** by Compze.Internals.Sql.SerializedData, and each of Compze's stores in a domain
  database registers it as of a later release of Compze: until then, no container resolves it. Its documentation now says
  that a migration program runs it before anything else uses the database through its container, and that the container
  checks the database as it first uses it after the migrator: it uses the database once `MigrateAsync` returns, and refuses
  it after a migration that failed.

## 0.1.0-alpha

- **The first release: what an application declares about its serialized data.** `SerializedDataVersionAttribute` on an
  assembly, `RenamedFromAttribute` on a renamed member and `RemovedMemberAttribute` on a type that a member was removed
  from, each with the version the change was made in; `ISerializedDataMigrator`, which an application's migration program
  runs, with `SerializedDataMigrationResult` and `SerializedDataVersions`. Compze.Internals.Serialization 0.78.0-alpha
  reads the declarations: each of its serializers refuses an invalid one, and `ICompzeSerializer.At` reads what was stored
  at earlier versions. Nothing implements `ISerializedDataMigrator` yet: a later release of Compze's packages does.

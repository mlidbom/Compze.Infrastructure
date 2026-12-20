# Changelog

All notable changes to Compze.SerializedData will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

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

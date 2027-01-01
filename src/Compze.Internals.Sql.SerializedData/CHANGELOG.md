# Changelog

All notable changes to Compze.Internals.Sql.SerializedData will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.87.0-alpha

- **Requires Compze.DependencyInjection 0.76.0-alpha or later (was 0.75.0-alpha),** in which passing async work to
  `IScopeFactoryMI.ExecuteInIsolatedScope` is a compile error, CS0619, whose message names the form to use. Its changelog says
  what else that changes for your code.
- Requires exactly Compze.Internals.Sql.Common 0.87.0-alpha, which requires Compze.Internals.Logging 0.79.0-alpha (was
  0.78.0-alpha) and Compze.Internals.TransactionsBX 0.83.0-alpha (was 0.81.0-alpha) or later. Its changelog says what that
  changes for your code.

## 0.86.1-alpha

- No code changes.

## 0.86.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires Compze.Threading 0.33.0 (was 0.32.1), Compze.DependencyInjection 0.75.0-alpha (was 0.74.0-alpha) and
  Compze.TypeIdentifiers 0.74.0-alpha (was 0.73.0-alpha) or later.** The assertion exceptions that Compze.Threading and
  Compze.DependencyInjection throw are the types of Compze.Internals.Contracts now, no longer those of Compze.Contracts: a
  `catch` or a test that names an old type may still compile, and no longer matches. The changelogs of
  [Compze.Threading](https://github.com/mlidbom/Compze.Threading/blob/Compze.Threading/v0.33.0/src/Compze.Threading/CHANGELOG.md#0330)
  and
  [Compze.DependencyInjection](https://github.com/mlidbom/Compze.DependencyInjection/blob/Compze.DependencyInjection/v0.75.0-alpha/src/Compze.DependencyInjection/CHANGELOG.md#0750-alpha)
  say which .NET exception to name instead.
- **No longer brings in Compze.Contracts,** which came with Compze.Threading, Compze.DependencyInjection and
  Compze.TypeIdentifiers. If your code uses it and got it only through Compze.Internals.Sql.SerializedData, it no longer
  compiles: reference Compze.Contracts 0.8.0 yourself, or move your code to Compze.Internals.Contracts.
- **Requires Compze.Internals.Serialization 0.117.0-alpha or later (was 0.81.0-alpha),** and so raises it past the breaking
  changes of its 0.116.0-alpha: raise Compze's packages to 0.116.0-alpha or later at the same time. With those up to
  0.115.0-alpha, a migration of a domain database fails with a `MissingMethodException`. Its changelog says what else
  changed.
- If you use Compze.DependencyInjection.Autofac or Compze.DependencyInjection.Microsoft, raise them to 0.75.0-alpha at the
  same time: each version of them requires the same version of Compze.DependencyInjection, exactly.
- If you use Compze.Internals.TypeIdentifiers.Interning, raise it to 0.76.0-alpha at the same time: each version of it
  requires one exact version of Compze.TypeIdentifiers.
- If you use Compze.Threading.Interprocess, raise it to 0.34.0-alpha at the same time: each version of it requires one exact
  version of Compze.Threading.

## 0.85.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires Compze.Internals.Contracts 0.9.0, which replaces Compze.Contracts.** If your code uses Compze.Contracts and got it
  only through Compze.Internals.Sql.SerializedData, it compiles as long as another package, such as Compze.Threading, brings it
  in. Don't count on that: reference Compze.Contracts 0.8.0 yourself, or move your code to Compze.Internals.Contracts, whose
  [changelog](https://github.com/mlidbom/Compze.Utilities/blob/main/src/Compze.Internals.Contracts/CHANGELOG.md) says how. The
  two work side by side.
- **Breaking for code that names the type of a failed assertion's exception:** `ArgumentAssertionFailedException` and
  `StateAssertionFailedException` are now those in `Compze.Internals.Contracts.Exceptions`, no longer those in
  `Compze.Contracts.Exceptions`. A `catch` or a test that names the old type may still compile, and no longer matches. Name
  .NET's `ArgumentException` and `InvalidOperationException` instead, from which the old and the new derive alike.
- Requires exactly Compze.Internals.Sql.Common 0.85.0-alpha, and Compze.Internals.Serialization 0.81.0-alpha (was 0.80.0-alpha)
  or later. The stored data format is unchanged.

## 0.84.0-alpha

**Breaking behavior.** `ISerializedDataMigrator.GetDatabaseVersionsAsync` and `ISerializedDataMigrator.MigrateAsync` throw
`System.InvalidOperationException` when the database records the version of an assembly that isn't in the container's type map.
Nothing in the database is changed. The message names each such assembly and says what to do:

- If the application still has the assembly, add it to the type map of the container that migrates.
- If a later build of the application has used the database, run that build, or restore the backup from before it.
- If the assembly was renamed, rename its record in the table `SerializedDataVersion`.
- If it was removed, and nothing of its types is stored any more, remove its record.

The message gives the SQL for the last two. **When a build renames or removes an assembly, include that statement in its deployment.**

`ISerializedDataMigrator.GetDatabaseVersionsAsync` now returns the versions of the assemblies in the type map only. Containers of
endpoints use a database that records other assemblies as before.

Requires at least Compze.SerializedData 0.4.0-alpha, Compze.DependencyInjection 0.74.0-alpha and Compze.Threading 0.32.1. The
stored data format is unchanged.

## 0.83.0-alpha

Requires exactly Compze.Internals.Sql.Common 0.83.0-alpha and at least Compze.TypeIdentifiers
0.73.0-alpha, Compze.SerializedData 0.3.0-alpha, Compze.DependencyInjection 0.73.0-alpha and
Compze.Threading 0.32.0. The stored data format is unchanged.

Upgrade this package and the Compze packages you use together with Compze.Threading 0.32.0.
Rebuild assemblies that call `ConfigureAwaitBX.caf` because its return types changed.

## 0.82.0-alpha

**Breaking API renames.** Recompile store migrators with Compze.Internals.Serialization 0.80.0-alpha
and Compze.SerializedData 0.2.0-alpha or later.

- `ISerializedDataMigration.From` → `ISerializedDataMigration.SourceVersions`.
- `ISerializedDataMigration.To` → `ISerializedDataMigration.TargetVersions`.
- In calls to `ISerializedDataMigration.RewriteInBatchesAsync`, update the named argument `keyOf:` → `keySelector:`.

## 0.81.0-alpha

- No code changes.

## 0.80.2-alpha

- Requires Compze.DependencyInjection 0.71.0-alpha at a minimum.

## 0.80.1-alpha

- If you cancel the opening of a migration connection, `ISerializedDataMigrator.GetDatabaseVersionsAsync` and
  `ISerializedDataMigrator.MigrateAsync` report `System.OperationCanceledException` with your token, including during
  a PostgreSQL TLS handshake.

## 0.80.0-alpha

- Requires Compze.Internals.Serialization 0.79.0-alpha or later and Compze.TypeIdentifiers 0.72.0-alpha or later,
  with its own [breaking changes in its CHANGELOG.md](https://github.com/mlidbom/Compze.TypeIdentifiers/blob/Compze.TypeIdentifiers/v0.72.0-alpha/src/Compze.TypeIdentifiers/CHANGELOG.md).
- **The database now records and checks the version of every assembly in `ITypeMap.Assemblies`**, including an
  assembly whose mapper maps no types. The serializer honours its declarations. An assembly with no declared
  version stays at version 0 and adds no row.
- **On upgrade**, if the database contains data and has no recorded version for such an assembly, the container
  treats that assembly as version 0. It refuses first use until migration if the build declares a positive version.
  Before migrating, verify that the assembly's data really is at version 0 or set its actual source version by
  hand. Reading newer data as version 0 can silently change values.

## 0.79.0-alpha

- **A store can rewrite a table in key order with `ISerializedDataMigration.RewriteInBatchesAsync`.** The store
  supplies its read and update commands, how to read a row and how to get its key. The migration passes the batch
  size to the read, runs each batch in its own transaction and stops after a short or empty batch. If a rewrite
  fails, that batch rolls back and earlier batches stay committed.

## 0.78.0-alpha

- **The first release: what Compze's stores in a domain database register to take part in its serialized data versions.**
  `SerializedDataStore(...)`, in the namespace `Compze.Internals.Sql.SerializedData.Wiring`, registers a store's
  `ISerializedDataStoreMigrator`. Its first call in a container registers the check, as the container first uses the
  database, that the database's stored data is at the versions its build declares of the assemblies it maps types of, and
  the implementation of Compze.SerializedData's `ISerializedDataMigrator`. `ISerializedDataMigration` is a migration as a
  store's migrator takes part in it.

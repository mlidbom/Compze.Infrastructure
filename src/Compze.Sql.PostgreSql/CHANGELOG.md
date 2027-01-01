# Changelog

All notable changes to Compze.Sql.PostgreSql will be documented in this file. Its changes up to 0.72.0-alpha, when it also held
what is Compze.Internals.Sql.PostgreSql now, are in Compze.Internals.Sql.PostgreSql's changelog.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.87.0-alpha

- No code changes. Requires exactly Compze.Internals.Sql.PostgreSql and Compze.Internals.Sql.Common 0.87.0-alpha, which require
  Compze.DependencyInjection 0.76.0-alpha (was 0.75.0-alpha), Compze.Internals.Logging 0.79.0-alpha (was 0.78.0-alpha) and
  Compze.Internals.TransactionsBX 0.83.0-alpha (was 0.81.0-alpha) or later. The changelog of Compze.Internals.Sql.Common says
  what that changes for your code.
- **An assembly compiled against an earlier version of Compze.Internals.Sql.PostgreSql needs a rebuild** if it calls the members
  of `Commands.NpgsqlCommandParameterExtensions`, which is now `Commands.NpgsqlCommandParameterBX`. Until then those calls fail with a
  `TypeLoadException`. Raise the Compze packages that store data in the domain database together with this one.

## 0.86.1-alpha

- No code changes. **Compze.Internals.Sql.Common 0.86.1-alpha, which it brings in, fixes a cancelled open over TLS on Windows:** it could
  rarely fail with an `NpgsqlException` instead of throwing an `OperationCanceledException`. Its changelog has the details.

## 0.86.0-alpha

- No code changes. Requires exactly Compze.Internals.Sql.PostgreSql and Compze.Internals.Sql.Common 0.86.0-alpha, which
  require Compze.Threading 0.33.0 (was 0.32.1) and Compze.DependencyInjection 0.75.0-alpha (was 0.74.0-alpha) or later. The
  changelog of Compze.Internals.Sql.Common says what that changes for your code.
- **No longer brings in Compze.Contracts,** which came with Compze.Threading and Compze.DependencyInjection. If your code
  uses it and got it only through Compze.Sql.PostgreSql, it no longer compiles: reference Compze.Contracts 0.8.0 yourself, or
  move your code to Compze.Internals.Contracts.

## 0.85.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires exactly Compze.Internals.Sql.PostgreSql and Compze.Internals.Sql.Common 0.85.0-alpha, which require
  Compze.Internals.Contracts 0.9.0 in place of Compze.Contracts.** If your code uses Compze.Contracts and got it only through
  Compze.Sql.PostgreSql, it compiles as long as another package, such as Compze.Threading, brings it in. Don't count on that:
  reference Compze.Contracts 0.8.0 yourself, or move your code to Compze.Internals.Contracts, whose
  [changelog](https://github.com/mlidbom/Compze.Utilities/blob/main/src/Compze.Internals.Contracts/CHANGELOG.md) says how. The
  two work side by side.
- **Breaking for code that names the type of a failed assertion's exception:** `ArgumentAssertionFailedException` is now the one
  in `Compze.Internals.Contracts.Exceptions`, no longer the one in `Compze.Contracts.Exceptions`. A `catch` or a test that names
  the old type may still compile, and no longer matches. Name .NET's `ArgumentException` instead, from which the old and the new
  derive alike.
- The changelogs of Compze.Internals.Sql.PostgreSql and Compze.Internals.Sql.Common apply to this upgrade too: the exceptions of
  failed assertions have changed type.

## 0.84.0-alpha

- No code changes. Requires at least Compze.DependencyInjection 0.74.0-alpha, Compze.Threading 0.32.1 and
  Compze.SerializedData 0.4.0-alpha.

## 0.83.0-alpha

Requires Compze.Internals.Sql.PostgreSql and Compze.Internals.Sql.Common at exactly 0.83.0-alpha.
Through them, the minimum versions are now Compze.DependencyInjection 0.73.0-alpha and
Compze.Threading 0.32.0.

Upgrade this package and the Compze packages you use together with Compze.Threading 0.32.0.
Rebuild assemblies that call `ConfigureAwaitBX.caf` because its return types changed.

## 0.82.0-alpha

No code changes. Through Compze.Internals.Sql.Common, this release requires Compze.SerializedData 0.2.0-alpha or later.
If you use Compze.Internals.Serialization, upgrade it to 0.80.0-alpha or later at the same time.

## 0.81.0-alpha

- No code changes.

## 0.80.2-alpha

- No code changes. Compze.Internals.Sql.Common now requires Compze.DependencyInjection 0.71.0-alpha or later.

## 0.80.1-alpha

- When you cancel an asynchronous connection open during the TLS handshake, the domain database now reports
  `System.OperationCanceledException` with your token. A genuine handshake failure still reaches you unchanged.

## 0.80.0-alpha

- No code changes.

## 0.79.0-alpha

- No code changes.

## 0.78.0-alpha

- **A domain database's schema gets two tables more,** `SerializedDataVersion` and `SerializedDataMigrationUnderWay`, which
  record the versions of the serialized data stored in it and mark a migration of it under way. They stay empty until
  Compze's stores register with Compze.Internals.Sql.SerializedData, in a later release of Compze, and a container then
  refuses a database that isn't at its build's versions: see Compze.SerializedData.

## 0.77.0-alpha

- No code changes. Requires Compze.DependencyInjection 0.70.0-alpha (previously 0.69.2-alpha), through
  Compze.Internals.Sql.Common.

## 0.76.0-alpha

- **Breaking for applications. Do not upgrade this package to 0.76.0-alpha on its own.** Compze through
  0.76.0-alpha calls a removed method when registering SQL storage for DocumentDb, Tessaging or the tevent store.
  Registration can throw `System.MissingMethodException` even if your application never calls the interner.
  Wait for the next Compze release that takes this SQL line together with the upcoming
  `Compze.Internals.TypeIdentifiers.Interning` 0.71.0-alpha packages. Upgrade them together.
- The domain database declaration is unchanged. If you also use the interner directly, switch to the upcoming
  `Compze.Internals.TypeIdentifiers.Interning.PostgreSql` 0.71.0-alpha.

## 0.75.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.74.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.73.0-alpha

- **Breaking.** `PgSqlDomainDatabase(connectionStringName)` reads its connection string from .NET's `IConfiguration`, which the
  container resolves: `ConnectionStrings:<connectionStringName>`. `IConfigurationParameterProvider` is gone: register the
  application's `IConfiguration` in the container instead.
- **Breaking: the package holds only the domain database declarations,** `PgSqlDomainDatabase(...)`, in
  `Compze.Sql.PostgreSql.Wiring` as before. What Compze's PostgreSQL backends share, the connection pool and connections, commands,
  schema and process locks, is Compze.Internals.Sql.PostgreSql, which this package references.

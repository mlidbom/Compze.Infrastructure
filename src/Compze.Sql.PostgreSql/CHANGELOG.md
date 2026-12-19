# Changelog

All notable changes to Compze.Sql.PostgreSql will be documented in this file. Its changes up to 0.72.0-alpha, when it also held
what is Compze.Internals.Sql.PostgreSql now, are in Compze.Internals.Sql.PostgreSql's changelog.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.76.0-alpha

- The domain database declaration is unchanged. Compze.Internals.Sql.PostgreSql no longer brings in
  Compze.TypeIdentifiers.Interning.PostgreSql. If you use the interner, switch to
  `Compze.Internals.TypeIdentifiers.Interning.PostgreSql` from 0.71.0-alpha alongside this upgrade.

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

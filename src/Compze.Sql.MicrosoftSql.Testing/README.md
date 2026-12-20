# Compze.Sql.MicrosoftSql.Testing

Test databases for Compze's named SQL Server domain databases, from a [DbPool](https://www.nuget.org/packages/Compze.DbPool.MicrosoftSql).

## Named domain databases in tests

`MsSqlTestDatabases()` on the root registrar supplies pooled databases to named domain database declarations. Select the pool before
declaring a named domain database. A late selection fails during registration. Pass a reservation length or use the pool's default. Clones
reuse the root's reservations. With the default `TestDatabaseSchemas.CreatedByPool`, the pool creates the tables declared
by the containers when it reserves each database. With `TestDatabaseSchemas.CreatedByUsers`, the containers create
the tables as they do in production.
A declaration given its connection string as well, such as `MsSqlDomainDatabase("Hub", connectionString)`, gets the pooled database for
its name too, and never uses the string.

```csharp
using Compze.Sql.MicrosoftSql.Testing;
using Compze.Sql.MicrosoftSql.Wiring;

IContainerBuilder builder = new MicrosoftContainerBuilder();
builder.Registrar.MsSqlTestDatabases();
using var root = builder.Build();

var hub = root.CreateCloneContainerBuilder();
hub.Registrar.MsSqlDomainDatabase("Hub");
using var container = hub.Build();
```

# Compze.Sql.MySql.Testing

Test databases for Compze's named MySQL domain databases, from a [DbPool](https://www.nuget.org/packages/Compze.DbPool.MySql).

## Named domain databases in tests

`MySqlTestDatabases()` on the root registrar supplies pooled databases to named domain database declarations. Select the pool before
declaring a named domain database. A late selection fails during registration. Pass a reservation length or use the pool's default. Clones
reuse the root's reservations. With the default `TestDatabaseSchemas.CreatedByPool`, the pool creates the tables declared
by the containers when it reserves each database. With `TestDatabaseSchemas.CreatedByUsers`, the containers create
the tables as they do in production.
A declaration given its connection string as well, such as `MySqlDomainDatabase("Hub", connectionString)`, gets the pooled database for
its name too, and never uses the string.

```csharp
using Compze.Sql.MySql.Testing;
using Compze.Sql.MySql.Wiring;

IContainerBuilder builder = new MicrosoftContainerBuilder();
builder.Registrar.MySqlTestDatabases();
using var root = builder.Build();

var hub = root.CreateCloneContainerBuilder();
hub.Registrar.MySqlDomainDatabase("Hub");
using var container = hub.Build();
```

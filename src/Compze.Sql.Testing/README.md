# Compze.Sql.Testing

By default, the [DbPool](https://www.nuget.org/packages/Compze.DbPool) creates the schema when it reserves a test
database (`TestDatabaseSchemas.CreatedByPool`). Choose `TestDatabaseSchemas.CreatedByUsers` to have the containers
that use the database create the schema as they do in production.

Use `SerializedDataVersionOverrideRegistrar.OverrideSerializedDataVersionOfAssemblyContaining<T>` to run a container as an
earlier or a later build of an assembly when checking or migrating its domain database. See
[Compze.SerializedData](https://www.nuget.org/packages/Compze.SerializedData).

Take the package of your database instead, which brings this one:
[Compze.Sql.PostgreSql.Testing](https://www.nuget.org/packages/Compze.Sql.PostgreSql.Testing),
[Compze.Sql.MySql.Testing](https://www.nuget.org/packages/Compze.Sql.MySql.Testing) or
[Compze.Sql.MicrosoftSql.Testing](https://www.nuget.org/packages/Compze.Sql.MicrosoftSql.Testing).

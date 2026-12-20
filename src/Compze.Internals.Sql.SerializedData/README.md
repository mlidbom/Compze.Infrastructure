# Compze.Internals.Sql.SerializedData

For Compze internal use only. Do not take a direct dependency on this package.

What [Compze](https://github.com/mlidbom/Compze)'s stores in a domain database register to take part in the database's
serialized data versions, which an application declares with
[Compze.SerializedData](https://www.nuget.org/packages/Compze.SerializedData). An application runs a migration through
`ISerializedDataMigrator`, and never needs this package.

- **`SerializedDataStore(...)`:** what each store's SQL layer calls with its migrator. The first call has the container
  check, as it first uses the database, that the stored data is at the versions the build declares, and registers
  `ISerializedDataMigrator`.
- **`ISerializedDataStoreMigrator`:** a store's part in a migration: it takes the locks the store's users take, refuses a
  row of a type the container doesn't map, and rewrites every value.
- **`ISerializedDataMigration`:** one migration, as a store's migrator takes part in it: the versions it migrates from and
  to, its batches, each in a database transaction of its own, and the verification of each rewritten value.

## License

Apache-2.0

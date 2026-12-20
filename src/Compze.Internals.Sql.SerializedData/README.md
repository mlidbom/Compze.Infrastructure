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
- A store reads at `ISerializedDataMigration.SourceVersions` and rewrites at `ISerializedDataMigration.TargetVersions`.
  Pass a stable, unique row key to `ISerializedDataMigration.RewriteInBatchesAsync` through its `keySelector`.
  Each batch runs in its own transaction. Check each rewritten value with `ISerializedDataMigration.VerifyRewrittenValue`.

## License

Apache-2.0

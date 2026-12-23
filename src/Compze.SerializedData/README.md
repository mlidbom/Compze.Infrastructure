# Compze.SerializedData

What an application declares about the data that [Compze](https://github.com/mlidbom/Compze) stores of its types: each
assembly's serialized data version, and each member renamed or removed in a version. A migration of the application's
domain database reads the declarations, and rewrites what was stored at earlier versions as the types are now. So a
stored member can be renamed without keeping its old name for good with `[JsonPropertyName]`.

## What is Compze?

Compze is a .NET framework for building expressive domains through **Teventive programming** and **Typermedia APIs**. [Learn more](https://compze.net/)

## What's in this package?

- **`SerializedDataVersionAttribute`:** an assembly's serialized data version, a number its developers increase with each
  change that previously stored data doesn't match.

  ```csharp
  [assembly: SerializedDataVersion(14)]
  ```

- **`RenamedFromAttribute`:** on a renamed member, the name it was stored as before the version it was renamed in.

  ```csharp
  [RenamedFrom("WhyRefused", version: 14)] public string? RefusalReason { get; }
  ```

- **`RemovedMemberAttribute`:** on a type, a member it had before the version it was removed in.

  ```csharp
  [RemovedMember("Discount", version: 14)] public class OrderSnapshot { … }
  ```

- With the application stopped and a backup taken, run `ISerializedDataMigrator.MigrateAsync` to rewrite the database's
  stored data at the versions the build declares. `SerializedDataMigrationResult.SourceVersions` and
  `SerializedDataMigrationResult.TargetVersions` give the versions before and after the migration.
  Call `SerializedDataVersions.GetVersion(assembly)` on either to get one assembly's version.

- **A build that renames or removes an assembly** renames or removes its record in the database too. The database records
  each assembly's version, and `ISerializedDataMigrator` refuses a database that records an assembly that the type map
  lacks, with a message that names the assembly and gives the statement to run.

When the application runs, valid declarations are ignored: only a migration applies them. An invalid one, such as one
above its assembly's version, is refused as soon as Compze's serializer meets its type, with a message that says what to
correct, so that the mistake fails the application's tests and not a migration. Once every database the application uses
is migrated past a version, the declarations of that version and earlier ones are deleted from the code, and
`SerializedDataVersionAttribute.MinimumSupportedVersion` is raised to it.

Compze.Internals.Sql.SerializedData implements `ISerializedDataMigrator`, and each of Compze's stores in a domain database
registers it.

## License

Apache-2.0

# Changelog

All notable changes to Compze.SerializedData will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.1.0-alpha

- **The first release: what an application declares about its serialized data.** `SerializedDataVersionAttribute` on an
  assembly, `RenamedFromAttribute` on a renamed member and `RemovedMemberAttribute` on a type that a member was removed
  from, each with the version the change was made in; `ISerializedDataMigrator`, which an application's migration program
  runs, with `SerializedDataMigrationResult` and `SerializedDataVersions`. Compze.Internals.Serialization 0.78.0-alpha
  reads the declarations: each of its serializers refuses an invalid one, and `ICompzeSerializer.At` reads what was stored
  at earlier versions. Nothing implements `ISerializedDataMigrator` yet: a later release of Compze's packages does.

# Changelog

All notable changes to Compze.SerializedData will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## Unreleased

- **The first release: what an application declares about its serialized data.** `SerializedDataVersionAttribute` on an
  assembly, `RenamedFromAttribute` on a renamed member and `RemovedMemberAttribute` on a type that a member was removed
  from, each with the version the change was made in; `ISerializedDataMigrator`, which an application's migration program
  runs, with `SerializedDataMigrationResult` and `SerializedDataVersions`. Compze.Internals.Sql.SerializedData implements
  `ISerializedDataMigrator`, and Compze's stores register it as of a later release of Compze: until then, no container
  resolves it.

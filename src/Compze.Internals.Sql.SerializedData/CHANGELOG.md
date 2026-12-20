# Changelog

All notable changes to Compze.Internals.Sql.SerializedData will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.79.0-alpha

- **A store can rewrite a table in key order with `ISerializedDataMigration.RewriteInBatchesAsync`.** The store
  supplies its read and update commands, how to read a row and how to get its key. The migration passes the batch
  size to the read, runs each batch in its own transaction and stops after a short or empty batch. If a rewrite
  fails, that batch rolls back and earlier batches stay committed.

## 0.78.0-alpha

- **The first release: what Compze's stores in a domain database register to take part in its serialized data versions.**
  `SerializedDataStore(...)`, in the namespace `Compze.Internals.Sql.SerializedData.Wiring`, registers a store's
  `ISerializedDataStoreMigrator`. Its first call in a container registers the check, as the container first uses the
  database, that the database's stored data is at the versions its build declares of the assemblies it maps types of, and
  the implementation of Compze.SerializedData's `ISerializedDataMigrator`. `ISerializedDataMigration` is a migration as a
  store's migrator takes part in it.

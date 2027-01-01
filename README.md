# Compze.Infrastructure

The infrastructure [Compze](https://github.com/mlidbom/Compze)'s frameworks run on: Compze's logging, Compze's serializer,
the SQL its components store their data in, and the unit of work they run in. What belongs here is what the frameworks run on, not the frameworks
themselves. "Internals" in a package's id says what it is developed for, not that other use is forbidden.

This repository was called Compze.Internals until December 2026; the packages kept their ids.

| Package | What it is |
|---|---|
| Compze.Abstractions | What Compze's frameworks have in common: `EntityId` and the `Entity` base classes, and `Option<T>`, a value that may be absent. |
| Compze.Internals.Logging | `CompzeLogger`, the logging Compze's components write through, to the backend the host chooses. |
| Compze.Internals.Logging.Serilog | A backend that writes Compze's log through Serilog. |
| Compze.Internals.Logging.Testing | For specifications of what code logs: `ILogRecorder`, which records what the process logs while a specification runs, and leaves the log itself as it is. |
| Compze.Internals.Serialization | Compze's serializer, on System.Text.Json, which each Compze component that keeps or sends a consumer's types builds its own serializer on: polymorphism through the type map, so renaming a type is free, and domain types as they are. |
| Compze.SerializedData | What an application's assemblies declare about the data Compze stores of their types: each assembly's serialized data version, and each member renamed or removed in a version, which a migration of a domain database reads to rewrite what was stored at earlier versions. |
| Compze.Internals.Sql.Common | The building blocks of Compze's SQL backends: connection pools, commands, schema contributions, process locks and test pools. |
| Compze.Internals.Sql.MicrosoftSql, .MySql and .PostgreSql | Those building blocks on SQL Server, MySQL and PostgreSQL. |
| Compze.Sql.MicrosoftSql, .MySql and .PostgreSql | The domain database that a container's Compze components store their data in, such as `PgSqlDomainDatabase("Accounts")`. |
| Compze.Sql.Testing, Compze.Sql.MicrosoftSql.Testing, .MySql.Testing and .PostgreSql.Testing | Test databases for an application's tests, lent by a [DbPool](https://github.com/mlidbom/Compze.DbPool), such as `PgSqlTestDatabases()`. |
| Compze.Internals.SystemBX | Compze's own small conveniences that .NET's base class library lacks, such as `ReentrancyGuard` and `StringIndenter`. |
| Compze.Internals.Testing | What Compze's specifications share: assertions on how long code takes, `PollAwaitExtensions`, which wait for a condition by polling, and `TestEnv`, which reads the settings of a test run. |
| Compze.Internals.TransactionsBX | Compze's helpers for `System.Transactions`: transaction scopes that flow across awaits with Compze's timeout, participants in a transaction, and work done just before a commit. |
| Compze.UnitOfWork | `container.ScopeFactory.ExecuteUnitOfWork(...)` pairs a fresh dependency injection scope with a transaction and passes the work its `UnitOfWork.IUnitOfWorkResolver`. |
| Compze.Internals.UnitOfWork | What Compze's frameworks need of the unit of work to take part in units of work that they didn't begin. |

Each package's own README.md, in `src/<package>`, says how to use it, and its CHANGELOG.md what changed in each version.
Their releases up to 0.75.0-alpha, Compze.Internals.Serialization's and Compze.UnitOfWork's up to 0.77.0-alpha,
Compze.Abstractions', Compze.Internals.SystemBX's and Compze.Internals.Testing's up to 0.109.0-alpha, and
Compze.Serialization.Testing's up to 0.115.0-alpha, in December 2026, were made from Compze.

## Building

The development commands, the C-* commands, build and test the repository. In PowerShell 7, at the root of a checkout:

```powershell
. ./load-development-commands.ps1   # imports this checkout's C-* commands
C-Build                             # builds, and counts the warnings in every project
C-Test                              # builds, runs every specification, and names each that failed
C-Get-Commands                      # lists the commands; Get-Help <command> -Full says all of each
```

They are in `DevScripts/`. The .NET SDK that `global.json` names is required.

The Sql specifications run on SQL Server, MySQL and PostgreSQL databases that a DbPool service lends, at 127.0.0.1:7531
unless the build sets `CompzeDbPoolService`. Which sql layers and containers they run on,
`test/Compze.Sql.InternalSpecifications/TestUsingSqlLayersAndContainers` says, which the first build makes from the example
beside it.

## License

Apache-2.0: see LICENSE.txt.

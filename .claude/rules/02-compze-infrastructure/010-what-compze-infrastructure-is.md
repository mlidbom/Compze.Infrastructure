# What Compze.Infrastructure is, and how this repository is laid out

The infrastructure Compze's frameworks run on, of the Compze family: Compze's logging, Compze's serializer, the SQL its
components store their data in, and the unit of work they run in. What belongs here is what the frameworks run on, not the frameworks themselves:
Tessaging and Teventive stay in Compze.

The fproj and its repository were called Compze.Internals until 2026-12-19, when they were renamed, since applications
call some of its packages directly (Magnus). The packages kept their ids. "Internals" in a package's id says what it is
developed for, not that other use is forbidden: "It is a disclaimer, not a prohibition" (Magnus, 2026-12-19).

The packages lived in Compze's repository and moved here with their history on 2026-12-19, at 0.75.0-alpha. The
serializer followed, and the unit of work with Compze's helpers for `System.Transactions`, each after Compze released it
at 0.77.0-alpha, so that they release on their own cadence, verified by their own specifications. Compze.Abstractions,
Compze.Internals.SystemBX and Compze.Internals.Testing followed on 2026-12-24, after Compze released them at 0.109.0-alpha,
since both Compze and Compze.Tessaging, as it becomes its own fproj, build on them. Compze.Serialization.Testing followed the same day,
rewritten to know no store.
Compze consumes them as packages, and so do Cloyt, Deskmancer and JAStudio.

> **Pre-1.0:** no compatibility constraints beyond what a release's changelog says. Optimize for the best long-term
> design. Code must still build with zero warnings, and every specification must still pass. The APIs may change faster
> than Compze's, but what they make public is designed to the library design rules all the same.

## Packages, in nine version lines

Each line's packages share one version, in `src/Directory.Build.props`, and are released together (Magnus, 2026-12-19).

- **The Abstractions line:**
  - **Compze.Abstractions:** what Compze's frameworks have in common: `EntityId`, `IEntity`, `Entity` and `VersionedEntity`,
    and `Option<T>`, a value that may be absent. It maps its own types for the `ITypeMap` of Compze.TypeIdentifiers. Used
    by Compze's frameworks and stores, and by Cloyt, Deskmancer and JAStudio. It requires Compze.Internals.SystemBX at a
    minimum.
- **The Logging line:**
  - **Compze.Internals.Logging:** `CompzeLogger`, the logging Compze's components write through, to the backend the host
    chooses. Used by Compze throughout, and by Cloyt, Deskmancer and JAStudio.
  - **Compze.Internals.Logging.Serilog:** a backend that writes Compze's log through Serilog. Used by Deskmancer.
- **The Serialization line:**
  - **Compze.Internals.Serialization:** Compze's serializer, on System.Text.Json, for what Compze's components keep or send
    of a consumer's types: tevents, tessages, documents and taggregate snapshots. Each component builds its serializer of
    its own on `ICompzeSerializer`, with rules of its own if it needs any, such as the tevent store leaving out what it keeps
    in columns. A polymorphic value's `$type` is its id in the `ITypeMap` of Compze.TypeIdentifiers, so a consumer renames
    its types freely. `ICompzeSerializer.At` reads data stored at earlier serialized data versions, as Compze.SerializedData's
    declarations say, for a migration and the serialization samples. `IStoredJson` compares stored JSON with its rewrite, for
    the samples and a migration's checks, and `RemovedMembersAttribute` names the members a type no
    longer has, which Cloyt uses until it moves to `RemovedMemberAttribute`. Compze's components, the tevent store, the
    document db, the memory image state store and Tessaging's endpoints, use it; Cloyt, Deskmancer and JAStudio get it
    through them. It requires Compze.SerializedData and Compze.Abstractions, for `Option<T>`, at a minimum.
  - **Compze.Serialization.Testing:** `ISerializationSamples`, a consumer's serialization samples: the JSON the serializer wrote of its
    types, in files read back by every later build. It calls the serializer directly, and knows no store (Magnus, 2026-12-24,
    [Shrink the serialization samples to one package on ICompzeSerializer?](cloyt:topic?id=e2f18beed5d948d3ac3372883b847123)). Used by the
    specifications of Compze, Cloyt and JAStudio. It uses the serializer's internals, and requires its exact version.
- **The SerializedData line:**
  - **Compze.SerializedData:** what an application's own assemblies declare about the data Compze stores of their types:
    `[assembly: SerializedDataVersion(14)]`, and `RenamedFromAttribute` and `RemovedMemberAttribute` with the version each
    change was made in. A migration of a domain database, run by `ISerializedDataMigrator`, reads what was stored at earlier
    versions as the declarations say, and rewrites it as the types are now; at run time the declarations are ignored. New
    on 2026-12-20, by the design of
    [Automated data-upgrade migrations](cloyt:topic?id=52f340630065403485558b65c688653a). It depends on nothing but the
    BCL, since every assembly that declares a version references it.
- **The Sql line:**
  - **Compze.Internals.Sql.Common**, **.MicrosoftSql**, **.MySql** and **.PostgreSql:** the building blocks of Compze's SQL
    backends and the interning backends of Compze.TypeIdentifiers. They share connection pools, commands, schema
    contributions, process locks and test pools. Sql.Common writes its warnings through Compze.Internals.Logging,
    which the line requires at a minimum. Each domain database's schema includes the record of the versions its serialized
    data is at, and the schema manager makes a container's checks of the database as it first uses it. They require
    Compze.SerializedData at a minimum, and must never depend on Compze.TypeIdentifiers or Compze.Internals.Serialization:
    TypeIdentifiers' interning, and its specifications, reference them and the packages below.
  - **Compze.Internals.Sql.SerializedData:** what Compze's stores in a domain database register to take part in its
    serialized data versions: `SerializedDataStore(...)`, `ISerializedDataStoreMigrator` and `ISerializedDataMigration`, with
    the check as a container first uses the database and the implementation of `ISerializedDataMigrator`. It reads the
    container's `ITypeMap`, so no other Sql package references it: Compze's stores do, as of
    [Data migrations step 4: migrating the memory image state store, inboxes and outboxes](cloyt:topic?id=f29ec0fbc6d24e5e86ef6b6df9b53622).
    It requires Compze.Internals.Serialization and Compze.TypeIdentifiers at a minimum.
  - **Compze.Sql.MicrosoftSql**, **.MySql** and **.PostgreSql:** the domain database that a container's Compze components
    store their data in, such as `PgSqlDomainDatabase("Accounts")`. Called by applications, Cloyt among them.
  - **Compze.Sql.Testing** and **Compze.Sql.MicrosoftSql.Testing**, **.MySql.Testing** and **.PostgreSql.Testing:** test
    databases for an application's tests, lent by a DbPool, such as `PgSqlTestDatabases()`, and
    `OverrideSerializedDataVersionOfAssemblyContaining<T>(...)`, which runs a container as an earlier or a later build.

  The Sql packages use each other's internals, and each requires the exact version of those whose internals it uses.
  Sql.Common runs its work outside a caller's transaction through Compze.Internals.TransactionsBX.
- **The SystemBX line:**
  - **Compze.Internals.SystemBX:** Compze's own small conveniences that the BCL lacks, its kitchen sink: they may change at
    any release, while Compze.SystemBX, in Compze.Utilities, has those with a stable API. Used by Compze throughout, and by
    Cloyt, Deskmancer and JAStudio. The older packages here have copies of the few helpers they use, from when it was
    Compze's.
- **The Testing line:**
  - **Compze.Internals.Testing:** what Compze's specifications share: assertions on how long code takes,
    `PollAwaitExtensions`, which wait for a condition by polling, and `TestEnv`, which reads the settings of a test run.
    Used by Compze's specifications only. It requires Compze.Internals.SystemBX and Compze.Internals.Logging at a minimum.
- **The TransactionsBX line:**
  - **Compze.Internals.TransactionsBX:** Compze's helpers for `System.Transactions`: `TransactionScopeBX`, whose scopes flow
    across awaits at `ReadCommitted` with Compze's timeout, `TransactionBX`'s work on commit or completion, the participants
    `VolatileTransactionParticipant` and `VolatileLambdaTransactionParticipant`, and `AsyncWorkBeforeCommit`. Used by
    Compze.UnitOfWork, Sql.Common, Compze's frameworks and stores, and Cloyt.
- **The UnitOfWork line:**
  - **Compze.UnitOfWork:** the unit of work, one dependency injection scope paired with one transaction, begun and committed
    together by `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWork` and its forms, which hand the work its
    `IUnitOfWorkResolver`. Every Tessaging handler receives one. Used by Compze's frameworks, Cloyt and JAStudio.
  - **Compze.Internals.UnitOfWork:** what Compze's frameworks need to take part in units of work that they didn't begin:
    `IUnitOfWorkResolver.FindManaging`, `IUnitOfWorkResolver.JoinAmbientTransaction`, `UnitOfWorkId.Current`
    and `UnitOfWorkId.TryReportPostCommitFailure`. Used by Compze.Tessaging and Compze.Teventive. It is the only package that gets
    Compze.UnitOfWork's internals, and requires its exact version.

## Layout

- `src/<package>`: each package, with its README.md (the package's readme on nuget.org) and its CHANGELOG.md.
- `test/Compze.Abstractions.Specifications`, `test/Compze.Internals.SystemBX.Tests` and
  `test/Compze.Internals.Testing.Specifications`: their packages' specifications, black-box on their public API.
- `test/Compze.Internals.Logging.Specifications`: Logging's specifications.
- `test/Compze.Internals.Serialization.Specifications`: the serializer's specifications, black-box on its public API.
- `test/Compze.Serialization.Testing.Specifications`: the serialization samples' specifications, black-box on their public API.
- `test/Compze.SerializedData.Specifications`: the specifications of Compze.SerializedData's `SerializedDataVersions`.
- `test/Compze.Internals.TransactionsBX.Specifications` and `test/Compze.UnitOfWork.Specifications`: their packages'
  specifications, the unit of work's on both dependency injection containers.
- `test/Compze.Sql.Specifications`: the Sql packages' black-box specifications, through their public API only, such as a
  domain database's serialized data versions and its migration, on each sql layer and container that
  `TestUsingSqlLayersAndContainers` lists, with databases a DbPool service lends.
- `test/Compze.Sql.InternalSpecifications`: the Sql packages' specifications of what only their internals reach, run the
  same way.
- `test/Compze.Infrastructure.Tests.CodePolicies`: the code policies, which judge the compiled assemblies.
- `test/Compze.Infrastructure.Tests.Compilation`: `LibraryConsumer`, which compiles code that uses the packages, for the
  specifications of which code compiles.
- `dev_docs/sql-coupling-inventory.md`: how the SQL packages moved out of Compze, and Magnus's decisions on it.
- Projects reference each other as projects, and the other Compze fprojs' packages as packages at the
  versions `Directory.Build.props` names: Compze.Internals.Contracts, Compze.Underscore, Compze.Unit and Compze.SystemBX
  of Compze.Utilities, Compze.Threading, Compze.Threading.Interprocess (Testing only), Compze.DependencyInjection,
  Compze.TypeIdentifiers (Abstractions, Serialization and Sql.SerializedData only) and Compze.DbPool in the libraries,
  Compze.Must, Compze.xUnitBDD, Compze.xUnitMatrix, Compze.Threading.Testing and Compze.DependencyInjection's containers in
  the specifications.

## A contract Compze relies on

Compze's specifications follow its commands through the `DiagnosticListener` named `Compze.Sql.Specifications`, event
`CommandTextAssigned`, which `DbCommandBX.SetCommandText` writes. Renaming either breaks Compze: tell compze-head first.

## Who owns it

`infra-head`, since 2026-12-19: the fproj, its main branch, and every release's go.

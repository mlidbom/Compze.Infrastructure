# What Compze.Internals is, and how this repository is laid out

Libraries for building Compze components, of the Compze family: Compze's logging, and the SQL its components store their
data in. "Internals" says what they are developed for, not that other use is forbidden: "It is a disclaimer, not a
prohibition" (Magnus, 2026-12-19). They lived in Compze's repository and moved here with their history on 2026-12-19, at
0.75.0-alpha, so that they release on their own cadence, verified by their own specifications. Compze consumes them as
packages, and so do Cloyt, Deskmancer and JAStudio.

> **Pre-1.0:** no compatibility constraints beyond what a release's changelog says. Optimize for the best long-term
> design. Code must still build with zero warnings, and every specification must still pass. The APIs may change faster
> than Compze's, but what they make public is designed to the library design rules all the same.

## Packages, in two version lines

Each line's packages share one version, in `src/Directory.Build.props`, and are released together (Magnus, 2026-12-19).

- **The Logging line:**
  - **Compze.Internals.Logging:** `CompzeLogger`, the logging Compze's components write through, to the backend the host
    chooses. Used by Compze throughout, and by Cloyt, Deskmancer and JAStudio.
  - **Compze.Internals.Logging.Serilog:** a backend that writes Compze's log through Serilog. Used by Deskmancer.
- **The Sql line:**
  - **Compze.Internals.Sql.Common**, **.MicrosoftSql**, **.MySql** and **.PostgreSql:** the building blocks of Compze's SQL
    backends: connection pools, commands, schema contributions, process locks and test pools. Used by Compze's backends
    alone. Sql.Common writes its warnings through Compze.Internals.Logging, which the line requires at a minimum.
  - **Compze.Sql.MicrosoftSql**, **.MySql** and **.PostgreSql:** the domain database that a container's Compze components
    store their data in, such as `PgSqlDomainDatabase("Accounts")`. Called by applications, Cloyt among them.
  - **Compze.Sql.Testing** and **Compze.Sql.MicrosoftSql.Testing**, **.MySql.Testing** and **.PostgreSql.Testing:** test
    databases for an application's tests, lent by a DbPool, such as `PgSqlTestDatabases()`.

  The Sql packages use each other's internals, and each requires the exact version of those whose internals it uses.

## Layout

- `src/<package>`: each package, with its README.md (the package's readme on nuget.org) and its CHANGELOG.md.
- `test/Compze.Internals.Logging.Specifications`: Logging's specifications.
- `test/Compze.Sql.InternalSpecifications`: the Sql packages' specifications, on each sql layer and container that
  `TestUsingSqlLayersAndContainers` lists, with databases a DbPool service lends.
- `test/Compze.Internals.Tests.CodePolicies`: the code policies, which judge the compiled assemblies.
- `dev_docs/sql-coupling-inventory.md`: how the SQL packages moved out of Compze, and Magnus's decisions on it.
- No FlexRef: projects reference each other as projects, and the other Compze fprojs' packages as packages at the
  versions `Directory.Build.props` names: Compze.Contracts, Compze.Underscore and Compze.SystemBX of Compze.Utilities,
  Compze.Threading, Compze.DependencyInjection, Compze.TypeIdentifiers' interning and Compze.DbPool, in the libraries;
  Compze.Must, Compze.xUnitBDD, Compze.xUnitMatrix, Compze.Threading.Testing and Compze.DependencyInjection's containers in
  the specifications.

## A contract Compze relies on

Compze's specifications follow its commands through the `DiagnosticListener` named `Compze.Sql.Specifications`, event
`CommandTextAssigned`, which `DbCommandBX.SetCommandText` writes. Renaming either breaks Compze: tell compze-head first.

## Who owns it

`internals-head`, since 2026-12-19: the fproj, its main branch, and every release's go.

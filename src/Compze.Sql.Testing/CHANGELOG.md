# Changelog

All notable changes to Compze.Sql.Testing will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.87.0-alpha

- Requires Compze.DbPool 0.47.1-alpha or later (was 0.46.1-alpha). The upgrade needs no newer DbPool service.
- **This matters if your tests run on Windows.** Once in a great while, Windows fails a test process's first connection to the
  DbPool service, and the test then failed with "No DbPool service was found", although the service ran. DbPool now connects once
  more.
- **`ServiceClient.DbPoolServiceNotFoundException` is thrown in fewer cases.** This matters if your code catches it, or searches a
  test run's output for it or its messages. DbPool now throws it only when every address of the service's machine refuses the
  connection, the machine's name doesn't resolve, or what answers isn't a DbPool service of this version. Every other failure to
  reach the service throws another exception, whose type isn't public, after 5 seconds of trying, or 45 when something accepts the
  connection and doesn't answer. The messages have changed too.
- **Requires Compze.DependencyInjection 0.76.0-alpha or later (was 0.75.0-alpha),** in which passing async work to
  `IScopeFactoryMI.ExecuteInIsolatedScope` is a compile error, CS0619, whose message names the form to use. Its changelog says
  what else that changes for your code.

## 0.86.1-alpha

- Requires Compze.DbPool 0.46.1-alpha or later (was 0.44.0-alpha). Its API is unchanged,
  and the upgrade needs no newer DbPool service.

## 0.86.0-alpha

- No code changes. Requires exactly Compze.Internals.Sql.Common 0.86.0-alpha, which requires Compze.Threading 0.33.0 (was
  0.32.1) and Compze.DependencyInjection 0.75.0-alpha (was 0.74.0-alpha) or later. Its changelog says what that changes for
  your code.
- **No longer brings in Compze.Contracts,** which came with Compze.Threading and Compze.DependencyInjection. If your code
  uses it and got it only through Compze.Sql.Testing, it no longer compiles: reference Compze.Contracts 0.8.0 yourself, or
  move your code to Compze.Internals.Contracts.

## 0.85.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires exactly Compze.Internals.Sql.Common 0.85.0-alpha, which requires Compze.Internals.Contracts 0.9.0 in place of
  Compze.Contracts.** If your code uses Compze.Contracts and got it only through Compze.Sql.Testing, it compiles as long as
  another package, such as Compze.Threading, brings it in. Don't count on that: reference Compze.Contracts 0.8.0 yourself, or
  move your code to Compze.Internals.Contracts, whose
  [changelog](https://github.com/mlidbom/Compze.Utilities/blob/main/src/Compze.Internals.Contracts/CHANGELOG.md) says how. The
  two work side by side.
- Compze.Internals.Sql.Common's changelog applies to this upgrade too: the exceptions of its failed assertions have changed
  type.
- Requires Compze.DbPool 0.44.0-alpha or later (was 0.42.0-alpha). The upgrade needs no newer DbPool service.

## 0.84.0-alpha

- No code changes. Requires at least Compze.DependencyInjection 0.74.0-alpha, Compze.Threading 0.32.1 and
  Compze.SerializedData 0.4.0-alpha.

## 0.83.0-alpha

Requires exactly Compze.Internals.Sql.Common 0.83.0-alpha and at least Compze.DbPool 0.42.0-alpha
and Compze.DependencyInjection 0.73.0-alpha. Both new and shared reservations now use
`IDbPool.GetDatabase`. A 0.41.0-alpha DbPool service can still serve these clients.

Upgrade this package and the Compze packages you use together with Compze.Threading 0.32.0.
Rebuild assemblies that call `ConfigureAwaitBX.caf` because its return types changed.

## 0.82.0-alpha

**Breaking API renames.** Update explicit schema choices and recompile. The pool still creates schemas by default.
Through Compze.Internals.Sql.Common, this release requires Compze.SerializedData 0.2.0-alpha or later.
If you use Compze.Internals.Serialization, upgrade it to 0.80.0-alpha or later at the same time.

- `TestDatabaseSchemas.SetUpByThePool` → `TestDatabaseSchemas.CreatedByPool`.
- `TestDatabaseSchemas.CreatedByTheirUsers` → `TestDatabaseSchemas.CreatedByUsers`.

## 0.81.0-alpha

- No code changes.

## 0.80.2-alpha

- Requires Compze.DbPool 0.41.0-alpha. Upgrade the database-specific Sql testing packages together to get the
  matching DbPool adapters and avoid NuGet warning NU1608 about a version conflict.
- When you cancel an asynchronous connection open, DbPool now preserves your cancellation token even if the
  driver reports a different one, as SqlClient can on SQL Server.
- Requires Compze.DependencyInjection 0.71.0-alpha at a minimum.

## 0.80.1-alpha

- Requires Compze.DbPool 0.40.0-alpha. Update any direct DbPool references together. A PostgreSQL test connection
  cancelled during the TLS handshake now reports `System.OperationCanceledException` with the caller's token.
  The service protocol is unchanged. Upgrade the service separately for the same fix during its shutdown.

## 0.80.0-alpha

- With Compze.Internals.Sql.SerializedData 0.80.0-alpha, `SerializedDataVersionOverrideRegistrar.OverrideSerializedDataVersionOfAssemblyContaining<T>`
  accepts any assembly in the container's `ITypeMap.Assemblies`, even when its mapper maps no types.

## 0.79.0-alpha

- No code changes.

## 0.78.0-alpha

- **`OverrideSerializedDataVersionOfAssemblyContaining<T>(version, minimumSupportedVersion)`** has a container run as a build
  in which the assembly containing `T` declares another serialized data version: for a specification of what a build does
  with a database that an earlier or a later build stored data in, as it checks the database's versions and migrates it.

## 0.77.0-alpha

- No code changes. Requires Compze.DependencyInjection 0.70.0-alpha (previously 0.69.2-alpha), through
  Compze.Internals.Sql.Common.

## 0.76.0-alpha

- The test database API is unchanged. This release requires Compze.Internals.Sql.Common 0.76.0-alpha.

## 0.75.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.74.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.73.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.72.0-alpha

- Requires Compze.DependencyInjection 0.69.2-alpha, up from 0.69.1-alpha, so a synchronous scope can finish
  after its container closes.

## 0.71.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.70.1-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.70.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.69.1-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.69.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.68.1-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.68.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.67.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.66.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.65.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.64.0-alpha

- **Every Compze package now releases at one version, and requires the Compze packages it depends on at exactly that
  version:** each release publishes all of them. Upgrade them together, all to one version: NuGet refuses a mix of
  versions.

## 0.18.1-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.22.1-alpha (was 0.22.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.18.0-alpha

- **Breaking: built against the packages that mark a bux BX, not CE:** BX marks a bux, our word for beautifying,
  simplifying extensions for another library. They are Compze.Internals.SystemBX 0.37.0-internal, which was
  Compze.Internals.SystemCE, and Compze.SystemBX 0.5.0-beta, which was Compze.SystemCE, with Compze.Unit 0.8.0 and the
  Threading family 0.29.0, released from [mlidbom/Compze.Utilities](https://github.com/mlidbom/Compze.Utilities). What code
  of yours that uses them renames:
  - `using Compze.SystemCE;` for `Unit` becomes `using Compze;`, needed only outside a namespace under `Compze`, and
    `using static Compze.SystemCE.UnitStatics;` becomes `using static Compze.UnitStatics;`.
  - The namespaces `Compze.SystemCE` and `Compze.Internals.SystemCE` become `Compze.SystemBX` and
    `Compze.Internals.SystemBX`, and each `CE` below them `BX`, such as `Compze.Internals.SystemBX.LinqBX`.
  - Their classes' `CE` becomes `BX`: `LazyCE` is `LazyBX`, `StringCE` is `StringBX`, and so on; `IAsyncLockCE` is `IAsyncLock`.
  Their changelogs list each.
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.37.0-alpha (was 0.36.0-alpha), Compze.DependencyInjection 0.25.0-alpha (was 0.24.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.22.0-alpha (was 0.21.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.17.0-alpha

- The SQL testing packages now use Compze.DbPool 0.36.0-alpha, whose pools that name no commit durability get the fastest the DbPool service can give, `CommitDurability.Fastest`, in place of `AsTheServerIs`.
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.36.0-alpha (was 0.35.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.16.0-alpha

- The SQL testing packages now use Compze.DbPool 0.35.0-alpha, whose pools choose a commit durability: the providers' testing packages pass it through.
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.35.0-alpha (was 0.34.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.15.0-alpha

- The SQL testing packages now use Compze.DbPool 0.34.0-alpha, which brings in Compze.Threading 0.28.0.
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.34.0-alpha (was 0.33.0-alpha), Compze.DependencyInjection 0.24.0-alpha (was 0.23.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.21.0-alpha (was 0.20.1-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.14.3-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.20.1-alpha (was 0.20.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.14.2-alpha

- **Requires newer minor versions of other Compze packages:** Compze.DependencyInjection 0.23.0-alpha (was 0.22.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.20.0-alpha (was 0.19.1-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.14.1-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.19.1-alpha (was 0.19.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.14.0-alpha

- **Uses DbPool 0.33.0-alpha,** whose client says what it saw when a request to the DbPool service got no answer: that it connected and sent the request, and that no answer came within 45 seconds. It no longer guesses that an older service or another program listens there. [DbPool 0.32.0-alpha release notes](https://github.com/mlidbom/Compze.DbPool/releases/tag/v0.32.0-alpha), [0.33.0-alpha](https://github.com/mlidbom/Compze.DbPool/releases/tag/v0.33.0-alpha).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.33.0-alpha (was 0.31.1-alpha), Compze.DependencyInjection 0.22.0-alpha (was 0.21.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.19.0-alpha (was 0.18.4-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.13.4-alpha

- **Internal: a test database pool's connections open through Compze.Sql.Common's `ConnectionSource.Open`,** which says in the log when an open, its database's reservation included, took two seconds or more. Nothing else a consumer of this package sees changed.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.18.4-alpha (was 0.18.3-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.13.3-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.18.3-alpha (was 0.18.2-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.13.2-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.18.2-alpha (was 0.18.1-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.13.1-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.18.1-alpha (was 0.18.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.13.0-alpha

- **Uses DbPool 0.31.0-alpha,** whose service creates its SQL Server databases one at a time, so that none fails on the model database's lock (error 1807), and whose connection opens that their cancellation token cancels always throw an `OperationCanceledException`. [DbPool release notes](https://github.com/mlidbom/Compze.DbPool/releases/tag/v0.31.0-alpha).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.31.0-alpha (was 0.30.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.12.0-alpha

- **Uses DbPool 0.30.0-alpha,** whose service can create its SQL Server databases' files in a folder of your choosing, and creates them with AUTO_CLOSE off. [DbPool release notes](https://github.com/mlidbom/Compze.DbPool/releases/tag/v0.30.0-alpha).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.30.0-alpha (was 0.28.0-alpha), Compze.DependencyInjection 0.21.0-alpha (was 0.20.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.18.0-alpha (was 0.17.5-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.9-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.17.5-alpha (was 0.17.4-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.8-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.17.4-alpha (was 0.17.3-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.7-alpha

- **Requires newer minor versions of other Compze packages:** Compze.DependencyInjection 0.20.0-alpha (was 0.19.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.17.3-alpha (was 0.17.2-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.6-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.17.2-alpha (was 0.17.1-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.5-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.17.1-alpha (was 0.17.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.4-alpha

- **Requires newer minor versions of other Compze packages:** Compze.DependencyInjection 0.19.0-alpha (was 0.18.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.17.0-alpha (was 0.16.4-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.3-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.16.4-alpha (was 0.16.3-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.2-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.16.3-alpha (was 0.16.2-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.1-alpha

- **Requires newer minor versions of other Compze packages:** Compze.DependencyInjection 0.18.0-alpha (was 0.17.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.16.2-alpha (was 0.16.1-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.11.0-alpha

- **Uses DbPool 0.28.0-alpha,** whose client tells the DbPool service whether a test runs on Windows, so that a service can have SQL Server tests on its own machine log in as their Windows accounts. [DbPool release notes](https://github.com/mlidbom/Compze.DbPool/releases/tag/v0.28.0-alpha).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.28.0-alpha (was 0.26.0-alpha), Compze.DependencyInjection 0.17.0-alpha (was 0.16.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.10.1-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.16.1-alpha (was 0.16.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.10.0-alpha

- **Uses DbPool 0.26.0-alpha.** The client identifies the process that opens each pool. With the 0.26.0-alpha service, a database reservation that times out names the three processes holding the most databases and shows how many each holds. [DbPool release notes](https://github.com/mlidbom/Compze.DbPool/releases/tag/v0.26.0-alpha).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.26.0-alpha (was 0.24.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.9.0-alpha

- **Internal: a database a test database pool lends has the driver throw away a session that may still hold a lock,** by clearing the driver's pool of its connection string, as Compze's session-held locks need. Nothing a consumer of this package sees changed.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.16.0-alpha (was 0.15.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.8.0-alpha

- **Built against DbPool 0.24.1-alpha.** Nothing a consumer of this package sees changed. [DbPool's changelog](https://github.com/mlidbom/Compze.DbPool/blob/main/CHANGELOG.md).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.24.1-alpha (was 0.23.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.7.0-alpha

- **Built against DbPool 0.23.0-alpha.** Nothing a consumer of this package sees changed. [DbPool's changelog](https://github.com/mlidbom/Compze.DbPool/blob/main/CHANGELOG.md).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.23.0-alpha (was 0.22.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.6.0-alpha

- **Built against DbPool 0.22.1-alpha,** whose pool hands out connections and never a connection string. Nothing a consumer of this package sees changed. [DbPool's changelog](https://github.com/mlidbom/Compze.DbPool/blob/main/CHANGELOG.md).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.22.1-alpha (was 0.21.0-alpha), Compze.DependencyInjection 0.16.0-alpha (was 0.15.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.15.0-alpha (was 0.14.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.5.0-alpha

- **Built against DbPool 0.21.0-alpha,** whose SQL Server pools keep a process's idle connections to the 16 databases it returned last. Nothing a consumer of this package sees changed. [DbPool's changelog](https://github.com/mlidbom/Compze.DbPool/blob/main/CHANGELOG.md).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.21.0-alpha (was 0.20.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.14.0-alpha (was 0.13.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.4.0-alpha

- **Built against DbPool 0.20.0-alpha and the Threading family 0.20.0-alpha,** which DbPool is built on, now released from [mlidbom/Compze.Utilities](https://github.com/mlidbom/Compze.Utilities), and with it Compze.Contracts 0.7.3, Compze.Unit 0.6.1-beta and Compze.Underscore 0.6.1-beta. Nothing a consumer of this package sees changed. [DbPool's changelog](https://github.com/mlidbom/Compze.DbPool/blob/main/CHANGELOG.md).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.20.0-alpha (was 0.19.0-alpha), Compze.DependencyInjection 0.15.0-alpha (was 0.14.1-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.13.0-alpha (was 0.12.0-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.3.0-alpha

- **Built against DbPool 0.19.0-alpha,** which drops Compze.DbPool.Sqlite and its machine-wide pools. Nothing a consumer of this package sees changed. [DbPool's changelog](https://github.com/mlidbom/Compze.DbPool/blob/main/CHANGELOG.md).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.19.0-alpha (was 0.18.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.2.1-alpha

- **The testing packages are SQL Server's, PostgreSQL's and MySQL's,** which the README lists. Compze dropped SQLite: it runs one writer at a time, so it could never be a fully supported persistence layer. Compze.Sql.Sqlite.Testing is discontinued.
- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.12.0-alpha (was 0.11.9-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.2.0-alpha

- **Built against DbPool 0.18.0-alpha.** Nothing a consumer of this package sees changed. [DbPool's changelog](https://github.com/mlidbom/Compze.DbPool/blob/main/CHANGELOG.md).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.18.0-alpha (was 0.16.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.1.5-alpha

- **Built against DbPool 0.16.0-alpha.** Nothing a consumer of this package sees changed. [DbPool's changelog](https://github.com/mlidbom/Compze.DbPool/blob/main/CHANGELOG.md).
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.16.0-alpha (was 0.14.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.1.4-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.11.9-alpha (was 0.11.8-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.1.3-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.11.8-alpha (was 0.11.7-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.1.2-alpha

- **Built against DbPool 0.14.0-alpha, the first release from DbPool's own repository,** [mlidbom/Compze.DbPool](https://github.com/mlidbom/Compze.DbPool), where its packages are now released together at one version. Nothing else changed.
- **Requires newer minor versions of other Compze packages:** Compze.DbPool 0.14.0-alpha (was 0.12.0-alpha), Compze.DependencyInjection 0.14.0-alpha (was 0.13.0-alpha). Upgrading to this version upgrades each package listed here too, so their changelogs apply to this upgrade as well.

## 0.1.1-alpha

- **Requires exact versions of the Compze packages whose internals it uses:** Compze.Sql.Common 0.11.7-alpha (was 0.11.6-alpha). Upgrading to this version upgrades each package listed here to exactly that version, so their changelogs apply to this upgrade as well.

## 0.1.0-alpha

- **What Compze's SQL testing packages share,** taken out of the DbPool packages as DbPool becomes a project of its own: `TestDatabaseSchemas`, formerly `Compze.DbPool.TestDatabaseSchemas`, now in the namespace `Compze.Sql.Testing`. Take the package of your database, which brings this one.

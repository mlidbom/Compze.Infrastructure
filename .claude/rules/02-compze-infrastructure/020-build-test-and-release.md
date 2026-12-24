# Building, testing and releasing

## Build and test through the C-* commands

Every build and test run goes through the development commands in `DevScripts/`. Load your checkout's own, in
PowerShell 7 at its root, and run them in the same session:

```powershell
. ./load-development-commands.ps1
C-Build                     # zero warnings: read the count in its last line, which covers every project
C-Test -NoBuild             # every specification; -Filter, -Iterations and the rest: Get-Help C-Test -Full
```

`C-Get-Commands` lists them. In Bash: `pwsh -NoProfile -Command '. ./load-development-commands.ps1; C-Test'`, whose exit
code is 1 when the command failed.

## CI

`.github/workflows/ci.yml` runs C-Build and C-Test on pushes to main and pull requests: on Linux in Release, with the
PostgreSQL and MySQL that GitHub's image has installed and SQL Server in a service container, and on Windows in Debug, with
the PostgreSQL and SQL Server LocalDB that GitHub's image has installed, and no MySQL. Each job writes the combinations of
the servers it has into each Sql specification project's `TestUsingSqlLayersAndContainers`, and starts a DbPool service that
owns them with Compze.DbPool's action `start-dbpool-service`, which first starts the servers that GitHub's image has
installed. The tag in the action's `uses:` line, once in each job, is the service's version. Raise it with
`CompzeDbPoolVersion` in `Directory.Build.props`. It may be above that version while the service's protocol is the same,
as DbPool's changelog says.

A push to another branch starts none: `gh workflow run ci.yml --ref <branch>` does. A push to main that changes only
`.aigents/` starts none either.

## The Sql specifications' databases

`test/Compze.Sql.Specifications` and `test/Compze.Sql.InternalSpecifications` each run each `[EachSqlLayerTheory]` once for
each line of `TestUsingSqlLayersAndContainers` beside its project file: a sql layer, `MsSql`, `MySql` or `PgSql`, and a container,
`Microsoft` or `Autofac`. Git ignores the file, so that each checkout chooses its own. The first build makes it from
`TestUsingSqlLayersAndContainers.example`, which lists all six combinations. A build copies it to the output folder, where
it is read, so rebuild after changing it. A specification about one layer's driver skips itself on the others.

The databases come from a DbPool service, through the Sql testing packages. Magnus's machines each run one at
127.0.0.1:7531, over their own three servers, which a build that sets no `CompzeDbPoolService` uses. To use threadripper's,
build with `-p:CompzeDbPoolService=192.168.0.11:7531`.

## Releasing

Each package belongs to the version line immediately after `Compze.` or `Compze.Internals.` in its package id. For
example, both Compze.Sql.Testing and Compze.Internals.Sql.Common belong to Sql. The packages of a line release together
at the version in `src/Directory.Build.props`, under `CompzeInternals<line>Version`: Abstractions, Logging, Serialization,
SerializedData, Sql, SystemBX, Testing, TransactionsBX and UnitOfWork. Compze released Compze.Internals.Serialization and
Compze.UnitOfWork last at 0.77.0-alpha, and Compze.Abstractions, Compze.Internals.SystemBX and Compze.Internals.Testing last
at 0.109.0-alpha, and Compze.Serialization.Testing last at the version its CHANGELOG.md says, before they moved here, and their tags came with their history: this repository's first release of each is above the
last version Compze published of it, which the shared feed shows. A release publishes each line whose packages no
release has tagged at its version, `<package>/v<version>`, and refuses a line tagged only in part. `infra-head`
decides each release and tells the heads of the fprojs that use a released package what will break. A breaking release
waits until Compze is ready to upgrade. Once the shared feed serves the release, `infra-head` tells those heads it
is available. Its memory keeps track of which fprojs use each package.

Between releases, a change writes what it changes for a consumer under `## Unreleased`, at the top of each changed
package's CHANGELOG.md: `C-Prepare-Release` turns that heading into the version, keeping the notes.

1. **Prepare on the work branch,** after its last merge of main: `C-Prepare-Release -Line <line>`, such as `-Line Sql`,
   raises the line's version, minor by default, `-Patch` for fixes alone, and gives each of its packages' CHANGELOG.md a
   heading `## <version>`. A line that main doesn't have yet, or none of whose packages has a release tag, keeps the
   version the branch gives it, as its first release. A Sql release that needs something new in Logging,
   TransactionsBX, SerializedData (through Sql.Common) or Serialization (through Sql.SerializedData) releases that line too,
   and so does a UnitOfWork release that needs something new in TransactionsBX,
   a Serialization release that needs something new in SerializedData or Abstractions, an Abstractions release that needs something new in
   SystemBX, and a Testing release that needs something new in SystemBX or Logging: prepare both lines. Under each heading, write
   what changed for a consumer of that package, and review each "No code changes." Commit.
2. **Check it as publishing will:** `C-SimulateRelease` packs every package and runs
   `.github/scripts/check_the_release.py` on them. It shows which packages the release publishes, and their notes.
3. **Verify:** push the branch, then `C-Verify-ReleaseCommit`, which runs CI on the pushed commit and requires it to pass
   with no warnings.
4. **The go:** send `infra-head` the SHA, each line and version, and the evidence. On its go, infra-head
   fast-forwards main to the SHA and pushes it, and the release runs with `C-Release -Commit <SHA>`. It runs
   `.github/workflows/publish.yml` on main, which requires main at the SHA and a passed CI run of it, packs and checks the
   release, and publishes it to the shared feed, nuget.compze.net, with the feed's key, the Actions secret
   `NUGET_FEED_KEY`. Once the shared feed serves the release, it creates each package's GitHub release and tag.
5. **Follow it:** `C-Release` returns once the shared feed serves the release; then tell `infra-head`. When following
   is interrupted, `C-Wait-ForReleaseToFinishPublishing` takes it up again. When GitHub hasn't started the run in 3
   minutes, `C-Release` fails and says so: run it again (Magnus, 2026-12-21). Nothing waits for nuget.org: it has locked
   Magnus's account since 2026-12-10, so the `nuget-org` job is paused (Magnus, 2026-12-19), and a run doesn't try it.

`C-Pack` packs every package at a trial version for a consumer to try before release. Select one line with
`C-Pack -Line Sql` or several with `C-Pack -Line Serialization,Sql`. Dependencies between selected lines use the trial
versions. Dependencies on other lines keep the versions in `src/Directory.Build.props`. Each run replaces the contents
of `artifacts/packages`.

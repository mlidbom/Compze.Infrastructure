---
name: who-is-told-of-an-internals-release
description: "which heads use which Compze.Infrastructure packages, and what each must hear before and after a release"
metadata:
  node_type: memory
  type: project
  originSessionId: 7002e048-37d4-4d18-8458-28babf192448
  modified: 2026-12-21T00:11:23.336Z
---

Who uses Compze.Infrastructure's packages (compze-head's handover, read in each consumer's `Directory.Packages.props`
2026-12-19):

- **compze-head:** every package. Compze's 12 SQL backends are the only users of `Compze.Internals.Sql.*`; it uses
  Logging throughout and `Compze.Sql.*.Testing` in its tests. It takes them at one property, `CompzeInternalsVersion`
  in `CompzePackagesFromOtherRepositories.props`, as a minimum. Compze's release that takes the Sql line's breaking
  release for TypeIdentifiers splits it into `CompzeInternalsSqlVersion` and `CompzeInternalsLoggingVersion`
  (compze-head, 2026-12-19). Serialization has a third, `CompzeInternalsSerializationVersion`: Compze's main took the
  package at 0.77.0-alpha on 2026-12-19 (9e1c5bcf0), and the serializer's source left Compze then.
- **tessaging-head:** every line, Compze.Internals.Testing, Compze.Serialization.Testing and the Compze.Sql testing packages in its specifications
  only (seen 2026-12-24). Compze.Tessaging is an fproj of its own since 2026-12-24, and Compze takes its releases, so ours comes first, then
  Tessaging's, then Compze's.
- **cloyt-head:** Compze.Sql.MicrosoftSql and .PostgreSql, Compze.Sql.Testing with .MicrosoftSql.Testing and
  .PostgreSql.Testing, and Compze.Internals.Logging.
- **jastudio-head:** Compze.Internals.Logging.
- **deskmancer-head:** Compze.Internals.Logging and .Serilog.
- **TypeIdentifiers' head, from its adopting-internals-sql pow (Magnus's go, 2026-12-19):** its three interning
  backends build on `Compze.Internals.Sql.*`, in place of its own copies. Since Compze.Internals.Sql no longer
  references its interning, the dependency at the fproj level runs both ways: the Sql line is upstream of TypeIdentifiers,
  and Serialization downstream. A breaking Sql release goes in this order: Compze.Infrastructure, then TypeIdentifiers, then
  Compze. Its backends require the Sql line only as a minimum, through `CompzeInternalsSqlVersion`, so a Sql release
  that leaves Sql.Common's engine API alone needs no TypeIdentifiers release, and Compze doesn't wait for one: only its
  specifications raise Sql, DbPool and the service tool (ti-head, 2026-12-21, Sql 0.83.0-alpha).
- **None:** DbPool, Utilities, Threading, DI, Loynks.
- **Compze.Internals.Sql.SerializedData** (Sql line, first released at 0.78.0-alpha on 2026-12-20): the data
  migrations' check and migrator. Only Compze's stores reference it, and it alone in the Sql line depends on
  TypeIdentifiers and Serialization. It must stay out of what TypeIdentifiers references: see
  [[contracts-other-fprojs-rely-on]].

**Compze.Internals.Serialization**, in a third version line, Serialization. Compze published it last at 0.77.0-alpha,
which this repository's line and tag record, so my first release of it is 0.78.0-alpha (2026-12-19):

- **compze-head:** its components build their serializers on it.
- **cloyt-head:** directly: `[RemovedMembers]` in 4 files, and the samples package.
- **jastudio-head:** through the samples package in its specifications.
- **deskmancer-head:** directly: its `Directory.Packages.props` references the package (seen 2026-12-20).
- All three also get it through Compze's Tessaging and Teventive packages.
- **Compze.Serialization.Testing,** the samples package, is in this line since 0.116.0-alpha (2026-12-24); Compze released it up to 0.115.0-alpha.
  cloyt-head uses it in Cloyt.Store.Specifications and AgentHarnessHosting.Specifications, pinned exactly in both `Directory.Packages.props`, and
  jastudio-head in JAStudio.Core.Specifications. compze-head uses it in Compze's two StoredFormats specifications. Deskmancer doesn't use it (all seen 2026-12-24).

**The SerializedData line** (Compze.SerializedData), new on 2026-12-20, first released at 0.1.0-alpha with
Serialization 0.78.0-alpha, which requires it at a minimum:

- **compze-head:** through Compze.Internals.Serialization, and directly once its stores implement the migrations
  (the data migrations' step 4) and its samples read at earlier versions (step 5).
- **deskmancer-head:** pins Compze.SerializedData directly (deskmancer-head, 2026-12-20), and raises it only with Compze.
- **cloyt-head:** references Compze.SerializedData directly (seen 2026-12-21), and is the only application that runs
  `ISerializedDataMigrator`, at each publish (seen 2026-12-23): ask it before changing what the migrator does.
- **jastudio-head:** through Serialization only, until its own assemblies declare
  serialized data versions. Cloyt moves off `RemovedMembersAttribute` to `RemovedMemberAttribute` in a later release:
  tell it well before the release that removes the old attribute.

**The UnitOfWork line** (Compze.UnitOfWork, and Compze.Internals.UnitOfWork pinned exact to it) and **the TransactionsBX
line** (Compze.Internals.TransactionsBX) came from Compze; my first release of each is 0.78.0-alpha (2026-12-19).
Compze.Internals.Sql.Common depends on TransactionsBX from Sql 0.77.0-alpha:

- **compze-head:** all three. Tessaging and Teventive run on the unit of work and its internals' package; Compze uses
  the transaction helpers throughout.
- **cloyt-head:** Compze.UnitOfWork and Compze.Internals.UnitOfWork, and the transaction helpers directly in 4 files
  (Internals.UnitOfWork seen 2026-12-21).
- **jastudio-head:** Compze.UnitOfWork.
- **deskmancer-head:** Compze.UnitOfWork, Compze.Internals.UnitOfWork and Compze.Internals.TransactionsBX, pinned
  directly (deskmancer-head, 2026-12-20; TransactionsBX seen 2026-12-21).
- A mix of Compze.UnitOfWork from this repository with an older Compze's Tessaging fails at run time, so its breaking
  releases go with Compze's release, which the others follow.

**The Abstractions, SystemBX and Testing lines** (Compze.Abstractions, Compze.Internals.SystemBX and Compze.Internals.Testing, one
package each) came from Compze, which released them last at 0.109.0-alpha; my first release of each is 0.110.0-alpha (2026-12-24):

- **compze-head:** all three, Testing in its specifications only.
- **cloyt-head, deskmancer-head and jastudio-head:** Abstractions and SystemBX, pinned directly (seen 2026-12-24). Cloyt pins them in each
  cfproj's `Directory.Packages.props` too, at exact versions.
- **None of them uses Testing** outside Compze.
- **Upstream:** Abstractions calls Compze.TypeIdentifiers, and Testing Compze.Threading.Interprocess, which requires an exact Compze.Threading. So a
  breaking release of either now needs these lines released on it, before Compze moves. So does any release of Threading that Compze is to take, breaking
  or not: Compze gets Interprocess only through Testing, and NuGet warns NU1608 until Testing requires the new one (0.33.0, 2026-12-24).

What each needs:

- **compze-head, before every release:** whether it breaks anything for Compze or its consumers. A breaking release is
  published only once compze-head has Compze's move prepared, and Compze releases right after it; the other heads hold
  in between, since NuGet's 0.x ranges let a consumer mix versions and fail at run time (the BX rename, 2026-12-14).
  My releases go before Compze's in the release order: agree the details with compze-head.
- **tessaging-head:** before and after every release, as compze-head.
- **compze-head, after:** when the shared feed serves it. Compze's next release raises `CompzeInternalsVersion` and its
  notice names it.
- **cloyt-head, jastudio-head, deskmancer-head:** told by me before and after, only those that use a released package.
  They raise their pins together with Compze, to the version Compze's notice names. Don't tell them to raise the Sql line
  ahead of Compze: the Sql packages pin each other exactly, and Compze's stores keep asking for the older
  Compze.Internals.Sql.SerializedData, so a consumer ahead of Compze gets NU1608 unless it lists every Sql package it gets
  through Compze. Cloyt hit this in 45 csprojs on Sql 0.80.1 with Compze 0.90 (2026-12-20), after I'd told cloyt-head to
  raise with 0.80.1.

Read the consumers' package files again before telling anyone, since this list changes. See also
[[contracts-other-fprojs-rely-on]].

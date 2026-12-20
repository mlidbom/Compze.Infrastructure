---
name: contracts-other-fprojs-rely-on
description: "what in Compze.Infrastructure another fproj silently relies on, and whom to tell before changing it"
metadata:
  node_type: memory
  type: project
  originSessionId: 1fd61422-1ddd-411b-8bab-c63111579a28
  modified: 2026-12-20T09:38:21.345Z
---

- **The `Compze.Sql.Specifications` listener:** Compze's specifications follow its commands through the
  `DiagnosticListener` of that name, event `CommandTextAssigned`, which `DbCommandBX.SetCommandText` writes. Renaming
  either breaks Compze: tell compze-head first.
- **SqlClient's cancellation as a plain `InvalidOperationException`** (`SqlExceptions.MsSql.IsCommandCancellation`):
  ti-head's `Compze.TypeIdentifiers.Sql.MicrosoftSql` has a copy, so an SqlClient upgrade that breaks one breaks both.
  Tell ti-head when you upgrade SqlClient.
- **No Sql package depends on Compze.TypeIdentifiers:** TypeIdentifiers' interning backends reference
  Compze.Internals.Sql.Common and its engine packages, and its interning specifications reference Compze.Sql.<engine>
  and Compze.Sql.<engine>.Testing. If one of those brought in TypeIdentifiers, built against an older version, a
  breaking TypeIdentifiers change would fail its own specifications until we released against it, and we couldn't do
  that until it was released (found 2026-12-20, on step 3 of the data migrations). A Sql-line package that only Compze's
  components reference may depend on it.

**Why:** compze-head's handover, 2026-12-19; the TypeIdentifiers point, my placement decision of 2026-12-20. See also [[who-is-told-of-an-internals-release]].

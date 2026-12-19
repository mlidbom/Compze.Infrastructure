---
name: contracts-other-fprojs-rely-on
description: what in Compze.Infrastructure another fproj silently relies on, and whom to tell before changing it
metadata:
  type: project
---

- **The `Compze.Sql.Specifications` listener:** Compze's specifications follow its commands through the
  `DiagnosticListener` of that name, event `CommandTextAssigned`, which `DbCommandBX.SetCommandText` writes. Renaming
  either breaks Compze: tell compze-head first.
- **SqlClient's cancellation as a plain `InvalidOperationException`** (`SqlExceptions.MsSql.IsCommandCancellation`):
  ti-head's `Compze.TypeIdentifiers.Sql.MicrosoftSql` has a copy, so an SqlClient upgrade that breaks one breaks both.
  Tell ti-head when you upgrade SqlClient.

**Why:** compze-head's handover, 2026-12-19. See also [[who-is-told-of-an-internals-release]].

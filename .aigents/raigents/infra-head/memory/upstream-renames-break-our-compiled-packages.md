---
name: upstream-renames-break-our-compiled-packages
description: "a rename in Threading, DI, TypeIdentifiers or DbPool that our compiled packages call means a release of ours on it before consumers raise it; caf() ties every awaiting line to Threading's awaitable types"
metadata:
  node_type: memory
  type: project
  originSessionId: 67b3fd60-d710-4c64-b1a8-3af8f4ee8602
  modified: 2026-12-20T22:20:13.033Z
---

A breaking rename upstream (Threading, DI, TypeIdentifiers, DbPool) breaks our already published packages at run time
whenever their IL calls the renamed type or member: a MissingMethodException or TypeLoadException, and NuGet warns of
nothing, since our packages require upstream versions only at a minimum.

- **`caf()` is the wide one:** its return types, `TaskAwaitableResumingOnTheThreadPool` and siblings, are in every
  awaiting package's IL. Threading's group 5 renames them (to `ThreadPoolResumingTaskAwaitable`…, 2026-12-20), which
  ties Logging, Sql, TransactionsBX and UnitOfWork to a release of ours on the new Threading.
- **Order:** the upstream fproj, then the other upstreams our specifications run (DI, DbPool, TypeIdentifiers' core),
  then us, then TypeIdentifiers' SQL interners (built on our Sql), then Compze, then the applications, raising together.
- **On each upstream breaking notice:** grep our `src` for every renamed sname, `caf` included for Threading, and ask
  for a trial pack, as ti-head did of us for Sql 0.81 (it made the move quick).

**Why:** Sql 0.81's renames would have broken TypeIdentifiers' interners silently in the same way; seen from both sides
on 2026-12-20.

See [[who-is-told-of-an-internals-release]] and [[contracts-other-fprojs-rely-on]].

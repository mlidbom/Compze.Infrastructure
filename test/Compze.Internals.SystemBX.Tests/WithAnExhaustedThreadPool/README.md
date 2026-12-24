# Synchronous operations of SystemBX with an exhausted thread pool

Each specification here runs one synchronous operation of a Compze.Internals.SystemBX surface through
`Testing.ExhaustedThreadPool` of Compze.Threading.Testing, in the nonparallel collection. An operation that finishes needs no
thread-pool thread; one that waits for one fails here every time. When an operation needs another actor to make progress,
that actor uses a dedicated thread. Every specification that exhausts the thread pool belongs in this namespace.

Run this checklist with `C-Test -Filter 'FullyQualifiedName~Compze.Internals.SystemBX.Tests.WithAnExhaustedThreadPool.'`.

| Surface | Synchronous operations | Implementations exercised |
|---|---|---|
| `IAsyncLock` | `Locked` waits for an independent flow to release its hold | Its one implementation |

The Threading family's own such specifications are in mlidbom/Compze.Threading.

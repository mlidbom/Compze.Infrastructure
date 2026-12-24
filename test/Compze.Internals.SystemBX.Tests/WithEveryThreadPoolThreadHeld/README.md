# Synchronous operations of SystemBX with every thread-pool worker held

Each specification here runs one synchronous operation of a Compze.Internals.SystemBX surface through
`TestInfrastructure.EveryThreadPoolThreadHeld`, in the nonparallel collection. An operation that finishes needs no pool thread;
one that waits for one fails here at once. When an operation needs another actor to make progress,
that actor uses a dedicated thread. Every specification that holds the pool belongs in this namespace.

Run this checklist with `C-Test -Filter 'FullyQualifiedName~Compze.Internals.SystemBX.Tests.WithEveryThreadPoolThreadHeld.'`.

| Surface | Synchronous operations | Implementations exercised |
|---|---|---|
| `IAsyncLock` and `IThrowOnReentrancyAsyncLock` | `Locked` waits for an independent flow to release its hold | Each public interface's own implementation |

The Threading family's own such specifications moved with it to mlidbom/Compze.Utilities on 2026-12-05.

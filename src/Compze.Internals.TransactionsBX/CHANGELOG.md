# Changelog

All notable changes to Compze.Internals.TransactionsBX will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.83.0-alpha

- **Renamed `Testing.TransactionInterceptorExtensions` to `Testing.TransactionTX`.** Source that calls its members as members, such as
  `transaction.FailOnPrepare()`, needs no change. Source that names the class does.
- **An assembly compiled against an earlier version needs a rebuild,** even if its source needs no change: its compiled calls name
  the old class, and fail with a `TypeLoadException`.
- The exception that `FailOnPrepare` throws when you give it none now has the message `TransactionTX.FailOnPrepare`.

## 0.82.0-alpha

- **Breaking for code that passes async work to a synchronous form of `TransactionScopeBX`:** passing a function that returns a
  `Task`, `Task<TResult>`, `ValueTask` or `ValueTask<TResult>` to `TransactionScopeBX.Execute` or
  `TransactionScopeBX.SuppressAmbient` is now a compile error, CS0619, whose message names the form to use. Such a call ended
  its `TransactionScope` while the work was still running: in `Execute`, the transaction could commit before the work had
  finished, and before it failed.
  - Use `TransactionScopeBX.ExecuteAsync` or `TransactionScopeBX.SuppressAmbientAsync`, and await it.
  - They take a function that returns a `Task`. For a `ValueTask`, pass an async lambda that awaits it.
  - To start work outside the ambient transaction and leave it running, as `SuppressAmbient(() => Task.Run(work))` was meant to,
    call `SuppressAmbientAsync(() => Task.Run(work))` without awaiting it.
  - Code that returned a task from a synchronous form on purpose, to await it after the commit, can assign it to a variable in the
    function instead.

## 0.81.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires Compze.Threading 0.33.0 (was 0.32.1) or later.** The assertion exceptions that Compze.Threading throws are the
  types of Compze.Internals.Contracts now, no longer those of Compze.Contracts: a `catch` or a test that names an old type
  may still compile, and no longer matches. Its
  [changelog](https://github.com/mlidbom/Compze.Threading/blob/Compze.Threading/v0.33.0/src/Compze.Threading/CHANGELOG.md#0330)
  says which .NET exception to name instead.
- **No longer brings in Compze.Contracts,** which came with Compze.Threading. If your code uses it and got it only through
  Compze.Internals.TransactionsBX, it no longer compiles: reference Compze.Contracts 0.8.0 yourself, or move your code to
  Compze.Internals.Contracts.
- If you use Compze.Threading.Interprocess, raise it to 0.34.0-alpha at the same time: each version of it requires one exact
  version of Compze.Threading.

## 0.80.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires Compze.Internals.Contracts 0.9.0, which replaces Compze.Contracts.** If your code uses Compze.Contracts and got it
  only through Compze.Internals.TransactionsBX, it compiles as long as another package, such as Compze.Threading, brings it in.
  Don't count on that: reference Compze.Contracts 0.8.0 yourself, or move your code to Compze.Internals.Contracts, whose
  [changelog](https://github.com/mlidbom/Compze.Utilities/blob/main/src/Compze.Internals.Contracts/CHANGELOG.md) says how. The
  two work side by side.
- **Breaking for code that names the type of a failed assertion's exception:** `StateAssertionFailedException` is now the one in
  `Compze.Internals.Contracts.Exceptions`, no longer the one in `Compze.Contracts.Exceptions`. A `catch` or a test that names
  the old type may still compile, and no longer matches. Name .NET's `InvalidOperationException` instead, from which the old and
  the new derive alike. `AssertionFailedException` has moved too, and derives from `Exception` alone, so code that names it must
  name the new type.
- Requires Compze.SystemBX 0.8.0-beta (was 0.7.0-beta) and Compze.Threading 0.32.1 (was 0.32.0) or later.

## 0.79.0-alpha

Requires Compze.Threading 0.32.0 or later. Earlier builds of the asynchronous transaction helpers
refer to awaitables that 0.32.0 renamed.

Upgrade this package and the Compze packages you use together with Compze.Threading 0.32.0.
Rebuild assemblies that call `ConfigureAwaitBX.caf` because its return types changed.

## 0.78.0-alpha

- **The first release: Compze's helpers for `System.Transactions`, out of Compze.Internals.SystemBX.** `TransactionScopeBX`,
  `TransactionBX`, `VolatileTransactionParticipant`, `VolatileLambdaTransactionParticipant`, `AsyncWorkBeforeCommit` and
  `Testing.TransactionInterceptorExtensions` moved here unchanged, into the namespace `Compze.Internals.TransactionsBX`: a
  code file that uses them needs `using Compze.Internals.TransactionsBX;`. `TransactionBX.OnCompletedWithoutCommitting`,
  which nothing used, is gone.
- `TransactionScopeBX.SuppressAmbient` returns what its function returns, as `SuppressAmbientAsync` does.

# Changelog

All notable changes to Compze.UnitOfWork will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.85.0-alpha

- **Requires Compze.DependencyInjection 0.76.0-alpha or later (was 0.75.0-alpha),** in which passing async work to
  `IScopeFactoryMI.ExecuteInIsolatedScope` is a compile error, CS0619, whose message names the form to use. Its changelog says
  what else that changes for your code.
- Requires Compze.Internals.TransactionsBX 0.83.0-alpha or later (was 0.82.0-alpha), which renames
  `Testing.TransactionInterceptorExtensions` to `Testing.TransactionTX`. Its changelog has the details.
- If you use Compze.DependencyInjection.Autofac or Compze.DependencyInjection.Microsoft, raise them to 0.76.0-alpha at the
  same time: each version of them requires the same version of Compze.DependencyInjection, exactly.

## 0.84.0-alpha

- **Breaking for code that passes async work to `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWork`:** passing it a function that
  returns a `Task`, `Task<TResult>`, `ValueTask` or `ValueTask<TResult>` is now a compile error, CS0619, whose message names the
  form to use. Such a unit of work could commit, and end its scope, while the work was still running, and nothing rolled back
  when the work then failed.
  - Use `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWorkAsync`, and await it.
  - It takes a function that returns a `Task`. For a `ValueTask`, pass an async lambda that awaits it.
  - Code that returned a task from `ExecuteUnitOfWork` on purpose, to await it after the commit, can assign it to a variable in
    the function instead.
- A documentation comment that refers to `ExecuteUnitOfWork{TResult}` without its parameters is now ambiguous, and gives the warning
  CS0419 where the compiler checks documentation comments. Name the parameters:
  `ExecuteUnitOfWork{TResult}(IScopeFactory, Func{IUnitOfWorkResolver, TResult})`.
- Requires Compze.Internals.TransactionsBX 0.82.0-alpha or later (was 0.81.0-alpha). Passing async work to the synchronous forms
  of its `TransactionScopeBX` is a compile error too.

## 0.83.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires Compze.Threading 0.33.0 (was 0.32.1) and Compze.DependencyInjection 0.75.0-alpha (was 0.74.0-alpha) or later.**
  The assertion exceptions that Compze.Threading and Compze.DependencyInjection throw are the types of
  Compze.Internals.Contracts now, no longer those of Compze.Contracts: a `catch` or a test that names an old type may still
  compile, and no longer matches. The changelogs of
  [Compze.Threading](https://github.com/mlidbom/Compze.Threading/blob/Compze.Threading/v0.33.0/src/Compze.Threading/CHANGELOG.md#0330)
  and
  [Compze.DependencyInjection](https://github.com/mlidbom/Compze.DependencyInjection/blob/Compze.DependencyInjection/v0.75.0-alpha/src/Compze.DependencyInjection/CHANGELOG.md#0750-alpha)
  say which .NET exception to name instead.
- **No longer brings in Compze.Contracts,** which came with Compze.Threading and Compze.DependencyInjection. If your code
  uses it and got it only through Compze.UnitOfWork, it no longer compiles: reference Compze.Contracts 0.8.0 yourself, or
  move your code to Compze.Internals.Contracts.
- Requires Compze.Internals.TransactionsBX 0.81.0-alpha or later (was 0.80.0-alpha).
- If you use Compze.DependencyInjection.Autofac or Compze.DependencyInjection.Microsoft, raise them to 0.75.0-alpha at the
  same time: each version of them requires the same version of Compze.DependencyInjection, exactly.
- If you use Compze.Threading.Interprocess, raise it to 0.34.0-alpha at the same time: each version of it requires one exact
  version of Compze.Threading.

## 0.82.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires Compze.Internals.Contracts 0.9.0, which replaces Compze.Contracts.** If your code uses Compze.Contracts and got it
  only through Compze.UnitOfWork, it compiles as long as another package, such as Compze.Threading, brings it in. Don't count on
  that: reference Compze.Contracts 0.8.0 yourself, or move your code to Compze.Internals.Contracts, whose
  [changelog](https://github.com/mlidbom/Compze.Utilities/blob/main/src/Compze.Internals.Contracts/CHANGELOG.md) says how. The
  two work side by side.
- **Breaking for code that names the type of a failed assertion's exception:** `StateAssertionFailedException` is now the one in
  `Compze.Internals.Contracts.Exceptions`, no longer the one in `Compze.Contracts.Exceptions`. A `catch` or a test that names
  the old type may still compile, and no longer matches. Name .NET's `InvalidOperationException` instead, from which the old and
  the new derive alike. `InvariantAssertionFailedException` has moved too, and derives from `Exception` alone, so code that
  names it must name the new type.
- Requires Compze.SystemBX 0.8.0-beta (was 0.7.0-beta), Compze.Internals.TransactionsBX 0.80.0-alpha (was 0.79.0-alpha),
  Compze.DependencyInjection 0.74.0-alpha (was 0.73.0-alpha) and Compze.Threading 0.32.1 (was 0.32.0) or later. If you also use
  Compze.Internals.UnitOfWork, upgrade it to 0.82.0-alpha at the same time.

## 0.81.0-alpha

Requires at least Compze.DependencyInjection 0.73.0-alpha, Compze.Internals.TransactionsBX 0.79.0-alpha
and Compze.Threading 0.32.0. If you also use Compze.Internals.UnitOfWork, upgrade it to 0.81.0-alpha
at the same time.

Upgrade this package and the Compze packages you use together with Compze.Threading 0.32.0.
Rebuild assemblies that call `ConfigureAwaitBX.caf` because its return types changed.

## 0.80.0-alpha

- The public API of Compze.UnitOfWork is unchanged. If you also use Compze.Internals.UnitOfWork,
  upgrade both packages together and recompile against the renamed participation extensions.

## 0.79.0-alpha

- **Breaking:** Removed `UnitOfWork.IDependencyInjectionContainerUnitOfWorkRunner`. Replace
  `container.ExecuteUnitOfWork(...)` with `container.ScopeFactory.ExecuteUnitOfWork(...)` and recompile.
  The asynchronous calls already use the scope factory.
- Requires Compze.DependencyInjection 0.71.0-alpha at a minimum.

## 0.78.0-alpha

- **Released from [Compze.Infrastructure](https://github.com/mlidbom/Compze.Infrastructure)** from this version on, with no
  change to its package id. Compze released it up to 0.77.0-alpha.
- **A unit of work can have a transaction timeout of its own:** `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWorkAsync(action,
  transactionTimeout)`, for work that runs longer by design, or must end sooner.
- Requires Compze.Internals.TransactionsBX in place of Compze.Internals.SystemBX.

## 0.77.0-alpha

- Requires Compze.DependencyInjection 0.70.0-alpha (previously 0.69.2-alpha). Upgrade any DI adapters to the same version.
  At shutdown the container reports failures of asynchronous scope cleanup it accepted. If cleanup fails after
  the container stops accepting it, DI rethrows the exception on the thread pool, which normally ends the process.
  Compze.DependencyInjection.ComponentSetExclusivityGuard is now internal.

## 0.76.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.75.0-alpha

- Start a unit of work outside any transaction. All overloads of `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWork`,
  `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWorkAsync` and `IDependencyInjectionContainerUnitOfWorkRunner.ExecuteUnitOfWork`
  now throw `System.InvalidOperationException` before running the work if there is an ambient transaction, even at
  `IsolationLevel.ReadCommitted`. Joining it let the call succeed while the caller could still roll back, and let
  completion callbacks run after the scope ended. To share a unit of work, pass its `UnitOfWork.IUnitOfWorkResolver`.

## 0.74.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.73.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.72.0-alpha

- When a unit of work owns its transaction, its runner can now report a failure from the Tessaging engine
  after transaction cleanup. The failure still reaches the caller of `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWork`
  or `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWorkAsync` after the write commits.
- Requires Compze.DependencyInjection 0.69.2-alpha. When the container closes during a commit,
  `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWork` can now finish without throwing `System.ObjectDisposedException`
  after a successful commit.

## 0.71.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.70.1-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.70.0-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.69.1-alpha

- No changes of its own: every release publishes all of Compze's packages.

## 0.69.0-alpha

- **The first release: the unit of work, out of Compze.DependencyInjection.** `IUnitOfWorkResolver`, `UnitOfWorkId` and
  the `ExecuteUnitOfWork` and `ExecuteUnitOfWorkAsync` runners moved here unchanged, into the namespace `Compze.UnitOfWork`:
  a code file that uses them needs `using Compze.UnitOfWork;`. The runners on an `IScopeFactory` are on
  `IScopeFactoryUnitOfWorkRunner`, and those on an `IDependencyInjectionContainer` on
  `IDependencyInjectionContainerUnitOfWorkRunner`. `UnitOfWorkResolver` is no longer public: a unit of work begins with
  `ExecuteUnitOfWork`.

# Changelog

All notable changes to Compze.UnitOfWork will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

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

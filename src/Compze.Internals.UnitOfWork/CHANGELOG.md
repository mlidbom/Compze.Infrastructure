# Changelog

All notable changes to Compze.Internals.UnitOfWork will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.85.0-alpha

- **Requires Compze.DependencyInjection 0.76.0-alpha or later (was 0.75.0-alpha),** in which passing async work to
  `IScopeFactoryMI.ExecuteInIsolatedScope` is a compile error, CS0619, whose message names the form to use. Its changelog says
  what else that changes for your code.
- Requires exactly Compze.UnitOfWork 0.85.0-alpha, which requires Compze.Internals.TransactionsBX 0.83.0-alpha or later (was
  0.82.0-alpha). Its changelog says what that changes for your code.

## 0.84.0-alpha

- No code changes. Requires exactly Compze.UnitOfWork 0.84.0-alpha, in which passing async work to
  `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWork` is a compile error. Its changelog says what to use instead.

## 0.83.0-alpha

- No code changes. Requires exactly Compze.UnitOfWork 0.83.0-alpha, which requires Compze.Threading 0.33.0 (was 0.32.1) and
  Compze.DependencyInjection 0.75.0-alpha (was 0.74.0-alpha) or later. Its changelog says what that changes for your code.
- **No longer brings in Compze.Contracts,** which came with Compze.Threading and Compze.DependencyInjection. If your code
  uses it and got it only through Compze.Internals.UnitOfWork, it no longer compiles: reference Compze.Contracts 0.8.0
  yourself, or move your code to Compze.Internals.Contracts.

## 0.82.0-alpha

Nothing changed in the API. What changed is what it is built on:

- **Requires exactly Compze.UnitOfWork 0.82.0-alpha, which requires Compze.Internals.Contracts 0.9.0 in place of
  Compze.Contracts.** If your code uses Compze.Contracts and got it only through Compze.Internals.UnitOfWork, it compiles as
  long as another package, such as Compze.Threading, brings it in. Don't count on that: reference Compze.Contracts 0.8.0
  yourself, or move your code to Compze.Internals.Contracts, whose
  [changelog](https://github.com/mlidbom/Compze.Utilities/blob/main/src/Compze.Internals.Contracts/CHANGELOG.md) says how. The
  two work side by side.
- Compze.UnitOfWork's changelog applies to this upgrade too: the exceptions of its failed assertions have changed type.
- Requires Compze.DependencyInjection 0.74.0-alpha (was 0.73.0-alpha) or later.

## 0.81.0-alpha

Requires exactly Compze.UnitOfWork 0.81.0-alpha and at least Compze.DependencyInjection 0.73.0-alpha.
Compze.UnitOfWork now requires Compze.Internals.TransactionsBX 0.79.0-alpha or later.

Upgrade this package and the Compze packages you use together with Compze.Threading 0.32.0.
Rebuild assemblies that call `ConfigureAwaitBX.caf` because its return types changed.

## 0.80.0-alpha

**Breaking API renames.** Recompile callers with Compze.UnitOfWork 0.80.0-alpha exactly.

- `IUnitOfWorkResolver.InTheAmbientTransaction` → `IUnitOfWorkResolver.JoinAmbientTransaction`.
- `IUnitOfWorkResolver.ThatBegan` → `IUnitOfWorkResolver.FindManaging`.
- `UnitOfWorkId.OfTheAmbientTransaction()` → `UnitOfWorkId.Current`. Read the static extension property
  without parentheses. It returns null outside a transaction.
- `UnitOfWorkId.TryReportAfterCommit` → `UnitOfWorkId.TryReportPostCommitFailure`.

## 0.79.0-alpha

- Requires Compze.UnitOfWork 0.79.0-alpha exactly. Replace `container.ExecuteUnitOfWork(...)` with
  `container.ScopeFactory.ExecuteUnitOfWork(...)` and recompile.
- Requires Compze.DependencyInjection 0.71.0-alpha at a minimum.

## 0.78.0-alpha

- **The first release: what Compze's frameworks need of Compze.UnitOfWork to take part in units of work that they didn't
  begin,** which Compze.Tessaging and Compze.Teventive used to reach through Compze.UnitOfWork's internals:
  `IUnitOfWorkResolver.ThatBegan`, `IUnitOfWorkResolver.InTheAmbientTransaction`, `UnitOfWorkId.OfTheAmbientTransaction`
  and `UnitOfWorkId.TryReportAfterCommit`, in the namespace `Compze.Internals.UnitOfWork`.

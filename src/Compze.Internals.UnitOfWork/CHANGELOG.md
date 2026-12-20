# Changelog

All notable changes to Compze.Internals.UnitOfWork will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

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

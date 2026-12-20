# Changelog

All notable changes to Compze.Internals.UnitOfWork will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## Unreleased

- Requires the exact matching version of Compze.UnitOfWork. Recompile callers of
  `container.ExecuteUnitOfWork(...)` using `container.ScopeFactory.ExecuteUnitOfWork(...)`.
- Requires Compze.DependencyInjection 0.71.0-alpha at a minimum.

## 0.78.0-alpha

- **The first release: what Compze's frameworks need of Compze.UnitOfWork to take part in units of work that they didn't
  begin,** which Compze.Tessaging and Compze.Teventive used to reach through Compze.UnitOfWork's internals:
  `IUnitOfWorkResolver.ThatBegan`, `IUnitOfWorkResolver.InTheAmbientTransaction`, `UnitOfWorkId.OfTheAmbientTransaction`
  and `UnitOfWorkId.TryReportAfterCommit`, in the namespace `Compze.Internals.UnitOfWork`.

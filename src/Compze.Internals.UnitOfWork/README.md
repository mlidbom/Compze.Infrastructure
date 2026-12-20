# Compze.Internals.UnitOfWork

For Compze internal use only. Do not take a direct dependency on this package.

What Compze's frameworks need of [Compze.UnitOfWork](https://www.nuget.org/packages/Compze.UnitOfWork) to take part in
units of work that they didn't begin. A consumer calls `container.ScopeFactory.ExecuteUnitOfWork(...)` and receives
the `UnitOfWork.IUnitOfWorkResolver` in the callback. That requires only Compze.UnitOfWork.

Import `Compze.Internals.UnitOfWork` to use these extensions.

- `IUnitOfWorkResolver.JoinAmbientTransaction(scopeResolver)` pairs the caller's scope with the ambient transaction.
  It throws if there is no ambient transaction.
- `IUnitOfWorkResolver.FindManaging(transaction)` returns the unit of work whose runner started the transaction,
  or null for a transaction the caller started.
- `UnitOfWorkId.Current` gives the identity of the ambient transaction's unit of work, or null outside a transaction.
- `UnitOfWorkId.TryReportPostCommitFailure(failure)` asks the runner to throw the failure after all commit handlers
  have run. It returns false when no runner manages the transaction.

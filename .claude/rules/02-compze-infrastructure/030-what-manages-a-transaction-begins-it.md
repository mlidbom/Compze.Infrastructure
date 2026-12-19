# What manages a transaction begins it; what takes part in one joins any

Nothing in Compze that manages a transaction lets code outside it have begun the transaction already. Magnus,
2026-12-19: "Yes. Nothing in compze that manages transactions allow some other external code to have already created
one." The same day he ruled that a unit of work refuses to start inside an existing transaction.

- **Managing means beginning the transaction and deciding its commit,** as `IScopeFactoryUnitOfWorkRunner.ExecuteUnitOfWork`
  and its forms do. Such code refuses an ambient transaction that it didn't begin, with a `State` assertion, an
  `InvalidOperationException`, saying to start outside any transaction.
- **Taking part doesn't refuse one:** a participant joins whatever transaction is ambient, such as Sql.Common's connection
  pools, `TransactionScopeBX` with `TransactionScopeOption.Required`, and `IUnitOfWorkResolver.InTheAmbientTransaction`, through
  which Compze.Tessaging's scoped publisher and sender work in a caller's own transaction. Magnus: "the DocumentDb session
  is not responsible for managing transactions. It just takes part."

**Why:** a unit of work keeps its promises only if it owns the commit. When it joined a caller's transaction, the call
returned success while the caller could still roll back, and the work after the commit ran after the unit of work's scope
was gone. That is how a forced shutdown leaked a SQL connection.

Before calling something a transaction manager, check that it begins or commits one.

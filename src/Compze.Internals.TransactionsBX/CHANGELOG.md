# Changelog

All notable changes to Compze.Internals.TransactionsBX will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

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

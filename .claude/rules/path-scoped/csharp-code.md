---
paths:
  - "**/*.cs"
---

# C# code conventions for Compze.Infrastructure

These are Compze's own conventions, as its packages in this repository follow them. The design principles — OO,
everything-in-its-place, naming, comments — are in the universal rules (`01-universal-shared`). Formatting and idiom-level
style — indentation, braces, `var`, expression bodies, casing, namespace = folder path, collection expressions, and the
like — is enforced by the ReSharper/Rider profile and reported automatically through the code-intelligence MCPs as
inspections (with quick-fixes), so it is not documented here. This file contains only what the tooling can't know: Compze's
library conventions and design rules no inspection covers.

## Contracts & null handling

- **Nullable reference types are enabled** in all projects.
- Use Compze.Internals.Contracts' asserters, `Contract.Argument`, `Contract.State` and `Contract.Invariant`:
  - `Argument.Assert(condition)` and `Argument.NotNull(value)` throw an `ArgumentAssertionFailedException`, which is an
    `ArgumentException`, or an `ArgumentNullException` for a null.
  - `State.Assert(condition)` and `State.NotNull(value)` throw a `StateAssertionFailedException`, which is an
    `InvalidOperationException`. `State.NotDisposed(...)` throws .NET's `ObjectDisposedException`.
  - `Invariant.Assert(condition)` throws an `InvariantAssertionFailedException`.
  - `Assert` reports the condition's source text. Where that isn't sufficient, pass a message: one interpolated string,
    `$"…"`, which is formatted only if the assertion fails, or, when a method creates the message, a lambda, `() => …`. A
    plain string doesn't compile.
- A project's `.GlobalUsings.cs` usually has `global using static Compze.Internals.Contracts.Contract;`, so that `Argument`
  and `State` need no `Contract.` prefix; the assertion methods are extension methods, which need
  `using Compze.Internals.Contracts;`.
- When you refer to an assertion exception that another library throws, use its .NET base type: `ArgumentException` or
  `InvalidOperationException`.
- In an expression, `value._assert().NotNull()` asserts a value and returns it as not null.
- Prefer these to manual if statements that throw.

## Extension methods

- Write cross-cutting helpers, and logic that operates on a type it doesn't own, as extension methods — usually on that
  type or its interface — for discoverability.
- **A bux's classes end in BX:** the extensions of another library's type, such as `AssemblyBX` and `DbCommandBX`. Our own
  interface implemented over another library's type is not a bux, and has no suffix.
- **A mixin's class ends in MI:** extension members that are part of the main API of one of our types, declared beside
  the type in its own package, are in `{TypeName}MI`, such as Compze.Tessaging's `IExactlyOnceTommandHandlerRegistrarMI`.
- **Extensions that another package adds to one of our types are in `{TypeName}{Feature}Extensions`,** .NET's suffix, such
  as Compze.Tessaging's `EndpointBuilderTestingExtensions`. No extension class ends in `CE`.
- **Use extension blocks, not the old `this T @this` syntax**, and always name the receiver `@this` —
  making it instantly recognizable:
  ```csharp
  extension(ContractAsserter @this)
  {
     public ContractAsserter NotNull<T>([NotNull] T? value, ...) { ... @this.ThrowNull(...); ... }
  }
  ```
- "Language-like" functional helpers are lowercase: `caf()`, `_mutate()`, `_tap()`.

## Async

- Use **`.caf()`** instead of `.ConfigureAwait(false)`, and `.caf(options)` instead of `.ConfigureAwait(options)`, on
  every `await` in library code. `caf()` is in Compze.Threading, which every package here that awaits depends on. Besides
  not capturing the synchronization context, it resumes on the thread pool, so the code after an await never runs on a
  non-pool thread that completed the task (`ConfigureAwaitBX`'s documentation says why, and what it costs).
  Compze.Infrastructure.Tests.CodePolicies' AwaitThroughCafPolicy fails on each ConfigureAwait that `caf()` replaces.

## No records

- **Do not use `record` or `record struct`.** Records encourage treating types as dumb data bags,
  discouraging proper OO design with encapsulation and behavior.
- If value equality is genuinely needed, implement `IEquatable<T>` explicitly.

## Primary constructors

- Create explicit fields for the arguments; do **NOT** use primary-constructor argument capturing.

## Default interface methods (mixins)

This codebase uses **default interface methods and extension methods extensively** as a mixin pattern. Interfaces often contain many convenience overloads and helper methods implemented as defaults that delegate to a small number of abstract members.

**Always check interfaces for default method implementations AND extension methods** before assuming a method doesn't exist or writing workarounds.

For example, in Compze.Threading's `IAwaitableCriticalSection`:

```csharp
// Abstract — implementors must provide these
IReadLock TakeReadLock(CancellationToken cancellationToken = default, LockTimeout? timeout = null);
IUpdateLock TakeUpdateLock(CancellationToken cancellationToken = default, LockTimeout? timeout = null);

// Default — delegates Action overload to Func overload
Unit Update(Action action, CancellationToken cancellationToken = default, LockTimeout? timeout = null) => Update(action.ToFunc(), cancellationToken, timeout);

// Default — delegates to abstract TakeReadLock
TReturn Read<TReturn>(Func<TReturn> func, CancellationToken cancellationToken = default, LockTimeout? timeout = null)
{
   using(TakeReadLock(cancellationToken, timeout)) return func();
}
```

## Collections

- Expose immutable types for outward-facing data: `IReadOnlyList<T>`, `IReadOnlyDictionary<K,V>`, `IReadOnlySet<T>`.

## File organization

- Generally, declare one primary type per file; nested classes and related small types in the same file are fine.
- Partial classes are split across files named `ClassName.Aspect.cs`.
- Prefix filenames with an underscore for grouped/supporting types.

## Never put a tagged comment in a doc comment

The catalog's rule on [inline comments](../01-universal-shared/code-standards/061-inline-comments.md) puts a comment
about a whole member in its doc comment. In Compze, and here, that doesn't apply to a
[tagged comment](../01-universal-shared/code-standards/062-tagged-todo-comments.md):

- **Never put one in a doc comment.** Doc comments are published, in a package's documentation file and on the website,
  and tagged comments are only for us. Magnus, 2026-11-25: "We do NOT want our todo comments in published docs EVER."
- When a tagged comment concerns a whole member or type, such as a type to be replaced, put it first in that member's or
  type's body; give an expression-bodied member a block body for it. Put a `rationale:violation-approved:` comment there
  too when the exception is the whole member or type.

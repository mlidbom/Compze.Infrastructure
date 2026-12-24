using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Transactions;

namespace Compze.Internals.TransactionsBX;

public static partial class TransactionScopeBX
{
   const string ExecuteRefusesAsyncWork = $"{nameof(Execute)} would end its {nameof(TransactionScope)} before async work has finished. Use {nameof(ExecuteAsync)}, and await it.";
   const string SuppressAmbientRefusesAsyncWork = $"{nameof(SuppressAmbient)} would end its {nameof(TransactionScope)} before async work has finished. Use {nameof(SuppressAmbientAsync)}, and await it.";

   ///<summary>Makes passing async work to <see cref="Execute(Action,TransactionScopeOption)"/> a compile error. Use <see cref="ExecuteAsync(Func{Task},TransactionScopeOption)"/>.</summary>
   ///<remarks>The compiler prefers this overload for any function that it sees returning a <see cref="Task"/>. It is generic, rather than<br/>
   /// taking a <see cref="Func{TResult}"/> of <see cref="Task"/>, because a lambda that always throws converts to that too, and is no async work.<br/>
   /// <paramref name="unused"/> only gives it a signature of its own: constraints are not part of one.</remarks>
   [Obsolete(ExecuteRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never), OverloadResolutionPriority(1)]
   public static TTask Execute<TTask>(Func<TTask> action, TransactionScopeOption option = TransactionScopeOption.Required, TTask? unused = null) where TTask : Task =>
      throw new NotSupportedException(ExecuteRefusesAsyncWork);

   ///<summary><see cref="Execute{TTask}(Func{TTask},TransactionScopeOption,TTask)"/>, for a <see cref="ValueTask"/>.</summary>
   ///<remarks>Only <see cref="ValueTask"/> itself meets the constraint, which names it in the one way that C# allows for a struct.</remarks>
   [Obsolete(ExecuteRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never), OverloadResolutionPriority(1)]
   public static TValueTask Execute<TValueTask>(Func<TValueTask> action, TransactionScopeOption option = TransactionScopeOption.Required, TValueTask? unused = null) where TValueTask : struct, IEquatable<ValueTask> =>
      throw new NotSupportedException(ExecuteRefusesAsyncWork);

   ///<summary><see cref="Execute{TTask}(Func{TTask},TransactionScopeOption,TTask)"/>, for a <see cref="ValueTask{TResult}"/>.</summary>
   [Obsolete(ExecuteRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never)]
   public static TResult Execute<TResult>(Func<ValueTask<TResult>> action, TransactionScopeOption option = TransactionScopeOption.Required) =>
      throw new NotSupportedException(ExecuteRefusesAsyncWork);

   ///<summary>Makes passing async work to <see cref="SuppressAmbient(Action)"/> a compile error, as <see cref="Execute{TTask}(Func{TTask},TransactionScopeOption,TTask)"/><br/>
   /// does. Use <see cref="SuppressAmbientAsync(Func{Task})"/>.</summary>
   [Obsolete(SuppressAmbientRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never), OverloadResolutionPriority(1)]
   public static TTask SuppressAmbient<TTask>(Func<TTask> action, TTask? unused = null) where TTask : Task =>
      throw new NotSupportedException(SuppressAmbientRefusesAsyncWork);

   ///<summary><see cref="SuppressAmbient{TTask}(Func{TTask},TTask)"/>, for a <see cref="ValueTask"/>.</summary>
   [Obsolete(SuppressAmbientRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never), OverloadResolutionPriority(1)]
   public static TValueTask SuppressAmbient<TValueTask>(Func<TValueTask> action, TValueTask? unused = null) where TValueTask : struct, IEquatable<ValueTask> =>
      throw new NotSupportedException(SuppressAmbientRefusesAsyncWork);

   ///<summary><see cref="SuppressAmbient{TTask}(Func{TTask},TTask)"/>, for a <see cref="ValueTask{TResult}"/>.</summary>
   [Obsolete(SuppressAmbientRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never)]
   public static TResult SuppressAmbient<TResult>(Func<ValueTask<TResult>> action) =>
      throw new NotSupportedException(SuppressAmbientRefusesAsyncWork);
}

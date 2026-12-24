using System.ComponentModel;
using System.Runtime.CompilerServices;
using Compze.DependencyInjection.Abstractions;

namespace Compze.UnitOfWork;

public static partial class IScopeFactoryUnitOfWorkRunner
{
   const string ExecuteUnitOfWorkRefusesAsyncWork = $"{nameof(ExecuteUnitOfWork)} would commit, and end the scope, before async work has finished. Use {nameof(ExecuteUnitOfWorkAsync)}, and await it.";

   extension(IScopeFactory @this)
   {
      ///<summary>Makes passing async work to <see cref="ExecuteUnitOfWork(IScopeFactory,Action{IUnitOfWorkResolver})"/> a compile error.<br/>
      /// Use <see cref="ExecuteUnitOfWorkAsync(IScopeFactory,Func{IUnitOfWorkResolver,Task})"/>.</summary>
      ///<remarks>The compiler prefers this overload for any function that it sees returning a <see cref="Task"/>. It is generic, rather than<br/>
      /// taking a function that returns <see cref="Task"/>, because a lambda that always throws converts to that too, and is no async work.<br/>
      /// <paramref name="unused"/> only gives it a signature of its own: constraints are not part of one.</remarks>
      [Obsolete(ExecuteUnitOfWorkRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never), OverloadResolutionPriority(1)]
      public TTask ExecuteUnitOfWork<TTask>(Func<IUnitOfWorkResolver, TTask> function, TTask? unused = null) where TTask : Task =>
         throw new NotSupportedException(ExecuteUnitOfWorkRefusesAsyncWork);

      ///<summary>Makes passing work that returns a <see cref="ValueTask"/> to <see cref="ExecuteUnitOfWork(IScopeFactory,Action{IUnitOfWorkResolver})"/> a compile error.<br/>
      /// Use <see cref="ExecuteUnitOfWorkAsync(IScopeFactory,Func{IUnitOfWorkResolver,Task})"/>, with an async lambda that awaits the work.</summary>
      ///<remarks>Only <see cref="ValueTask"/> itself meets the constraint, which names it in the one way that C# allows for a struct.</remarks>
      [Obsolete(ExecuteUnitOfWorkRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never), OverloadResolutionPriority(1)]
      public TValueTask ExecuteUnitOfWork<TValueTask>(Func<IUnitOfWorkResolver, TValueTask> function, TValueTask? unused = null) where TValueTask : struct, IEquatable<ValueTask> =>
         throw new NotSupportedException(ExecuteUnitOfWorkRefusesAsyncWork);

      ///<summary>Makes passing work that returns a <see cref="ValueTask{TResult}"/> to <see cref="ExecuteUnitOfWork(IScopeFactory,Action{IUnitOfWorkResolver})"/> a compile error.<br/>
      /// Use <see cref="ExecuteUnitOfWorkAsync{TResult}"/>, with an async lambda that awaits the work.</summary>
      [Obsolete(ExecuteUnitOfWorkRefusesAsyncWork, error: true), EditorBrowsable(EditorBrowsableState.Never)]
      public TResult ExecuteUnitOfWork<TResult>(Func<IUnitOfWorkResolver, ValueTask<TResult>> function) =>
         throw new NotSupportedException(ExecuteUnitOfWorkRefusesAsyncWork);
   }
}

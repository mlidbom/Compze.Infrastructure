namespace Compze.Internals.SystemBX.ThreadingBX;

public static class SyncOrAsyncBX
{
   ///<summary>The function as an async one, which runs it when called and returns its result as a completed task: for code that<br/>
   /// takes an async function, called with a synchronous one.</summary>
   public static Func<Task<TResult>> ToCompletedTaskFunc<TResult>(this Func<TResult> func) =>
      () => Task.FromResult(func());

   internal static Func<Task<Unit>> ToCompletedTaskFunc(this Action action) =>
      () =>
      {
         action();
         return Task.FromResult(unit);
      };
}

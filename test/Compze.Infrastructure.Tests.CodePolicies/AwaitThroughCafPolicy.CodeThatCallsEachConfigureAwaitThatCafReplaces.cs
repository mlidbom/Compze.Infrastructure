using System.Runtime.CompilerServices;

namespace Compze.Infrastructure.Tests.CodePolicies;

public static partial class AwaitThroughCafPolicy
{
   ///<summary>Calls each ConfigureAwait that caf replaces, in each kind of member the compiler generates code for, for<br/>
   /// <see cref="It_finds_each_call_to_a_ConfigureAwait_that_caf_replaces_in_any_member_whether_awaited_or_not"/>. Never run.</summary>
   static class CodeThatCallsEachConfigureAwaitThatCafReplaces
   {
      internal static async Task AwaitsATaskOfAnAsyncMethod() => await AnAsyncMethod().ConfigureAwait(false);

      internal static async Task AwaitsATaskConfiguredByOptions() => await AnAsyncMethod().ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

      internal static async Task<int> AwaitsATaskOfAResultConfiguredByOptions() => await Task.FromResult(1).ConfigureAwait(ConfigureAwaitOptions.None);

      internal static async Task AwaitsAValueTask() => await ValueTask.CompletedTask.ConfigureAwait(false);

      internal static async Task<int> AwaitsAValueTaskOfAResult() => await ValueTask.FromResult(1).ConfigureAwait(false);

      internal static Func<Task> AwaitsInALambda() => async () => await AnAsyncMethod().ConfigureAwait(false);

      internal static Task AwaitsInALocalFunction()
      {
         return Awaits();

         static async Task Awaits() => await AnAsyncMethod().ConfigureAwait(false);
      }

      internal static async Task DisposesInAnAwaitUsing()
      {
         await using var stream = new MemoryStream().ConfigureAwait(false);
      }

      internal static async Task EnumeratesInAnAwaitForeach()
      {
         await foreach(var _ in AnAsyncIterator().ConfigureAwait(false)) {}
      }

      internal static async Task EnumeratesWithACancellationTokenInAnAwaitForeach(CancellationToken cancellation)
      {
         await foreach(var _ in AnAsyncIterator().WithCancellation(cancellation).ConfigureAwait(false)) {}
      }

      internal static ConfiguredTaskAwaitable ReturnsATaskConfiguredButNotAwaited() => AnAsyncMethod().ConfigureAwait(false);

      static async Task AnAsyncMethod() => await Task.Yield();

      static async IAsyncEnumerable<int> AnAsyncIterator()
      {
         await Task.Yield();
         yield return 1;
      }
   }
}

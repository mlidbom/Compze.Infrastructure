namespace Compze.Infrastructure.Tests.CodePolicies;

public static partial class SynchronousWaitsThatMissCancellationsPolicy
{
   ///<summary>Calls each synchronous wait that can miss its cancellation, for<br/>
   /// <see cref="It_finds_each_call_to_a_synchronous_wait_that_can_miss_its_cancellation"/>. Never run.</summary>
#pragma warning disable VSTHRD002 //rationale:violation-approved:Magnus-2026-12-05: This code exists to call each synchronous wait the policy forbids, Task's among them, so that the policy's own test finds them; it never runs.
   static class CodeThatCallsEachWaitThatCanMissItsCancellation
   {
      internal static void WaitsForAManualResetEventSlim(ManualResetEventSlim manualResetEvent, CancellationToken cancellationToken)
      {
         manualResetEvent.Wait(cancellationToken);
         manualResetEvent.Wait(1, cancellationToken);
         manualResetEvent.Wait(TimeSpan.Zero, cancellationToken);
      }

      internal static void WaitsForATask(Task task, CancellationToken cancellationToken)
      {
         task.Wait(cancellationToken);
         task.Wait(1, cancellationToken);
         task.Wait(TimeSpan.Zero, cancellationToken);
      }

      internal static void WaitsForAllTasks(Task[] tasks, CancellationToken cancellationToken)
      {
         Task.WaitAll(tasks, cancellationToken);
         Task.WaitAll(tasks, 1, cancellationToken);
         Task.WaitAll(tasks.AsEnumerable(), cancellationToken);
      }

      internal static void WaitsForAnyTask(Task[] tasks, CancellationToken cancellationToken)
      {
         Task.WaitAny(tasks, cancellationToken);
         Task.WaitAny(tasks, 1, cancellationToken);
      }

      internal static void WaitsForACountdownEvent(CountdownEvent countdownEvent, CancellationToken cancellationToken)
      {
         countdownEvent.Wait(cancellationToken);
         countdownEvent.Wait(1, cancellationToken);
         countdownEvent.Wait(TimeSpan.Zero, cancellationToken);
      }

      internal static void SignalsAndWaitsAtABarrier(Barrier barrier, CancellationToken cancellationToken)
      {
         barrier.SignalAndWait(cancellationToken);
         barrier.SignalAndWait(1, cancellationToken);
         barrier.SignalAndWait(TimeSpan.Zero, cancellationToken);
      }

      internal static Action WaitsForATaskOfAResultInALambda(Task<int> task, CancellationToken cancellationToken) => () => task.Wait(cancellationToken);
   }
#pragma warning restore VSTHRD002
}

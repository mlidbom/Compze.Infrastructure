using System.Reflection;
using Compze.Infrastructure.Tests.CodePolicies.Infrastructure;
using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Infrastructure.Tests.CodePolicies;

///<summary>Keeps this repository's libraries off the synchronous waits that, on .NET 11, now and then miss a cancellation: the waits that wait<br/>
/// on a <see cref="ManualResetEventSlim"/> while they observe a <see cref="CancellationToken"/>. Such a wait checks the token before it takes<br/>
/// the lock it waits under, so a cancellation that wakes its waiters in between wakes no one, and the wait goes on until its timeout, or for<br/>
/// good. Compze.Threading waits through a wait of its own instead, which observes the token by a task the token completes.</summary>
///<remarks>Why: Compze.Threading's in-process monitor's synchronous condition wait missed its cancellation on Compze's CI, and waited 30<br/>
/// seconds for its timeout (topic 1e4d8aa91ae14cc6a245309336387b5c). The race needs the waiting thread to stall within a few instructions,<br/>
/// so no specification can make it happen every time: this policy is what finds each such wait.</remarks>
///<remarks>How: it reads the compiled IL of every method of the library assemblies, and fails on each call to an overload with a<br/>
/// <see cref="CancellationToken"/> parameter of <see cref="ManualResetEventSlim.Wait()"/>, <see cref="Task.Wait()"/>,<br/>
/// <see cref="Task.WaitAll(Task[])"/>, <see cref="Task.WaitAny(Task[])"/>, <see cref="CountdownEvent.Wait()"/> or<br/>
/// <see cref="Barrier.SignalAndWait()"/>, each of which waits on a ManualResetEventSlim that observes the token.<br/>
/// <see cref="SemaphoreSlim"/>'s waits, and those built on them such as BlockingCollection's, check the token under the lock they wait<br/>
/// under, and miss nothing.</remarks>
public static partial class SynchronousWaitsThatMissCancellationsPolicy
{
   [XF] public static void No_library_calls_a_synchronous_wait_that_can_miss_its_cancellation()
   {
      //todo: dotnet/runtime#129083 moved ManualResetEventSlim.Wait's check of its CancellationToken out of the lock it waits under, in .NET 11.
      //   Once a .NET release fixes it, this policy goes, and so can Compze.Threading's SynchronousWaitBX.
      AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();
      CallsToAWaitThatCanMissItsCancellationIn(AppDomain.CurrentDomain.AllLibraryTypesOfThisRepository()).Must().SequenceEqual([]);
   }

   ///<summary>What the policy reaches: each of those waits, wherever the compiler puts the code that calls it. Without this, a change to the<br/>
   /// waits' overloads could blind the policy, and it would pass having found nothing.</summary>
   [XF] public static void It_finds_each_call_to_a_synchronous_wait_that_can_miss_its_cancellation()
   {
      var member = typeof(CodeThatCallsEachWaitThatCanMissItsCancellation).FullName;
      CallsToAWaitThatCanMissItsCancellationIn(typeof(CodeThatCallsEachWaitThatCanMissItsCancellation).AndTheTypesNestedInIt())
        .Must().SequenceEqual([
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.SignalsAndWaitsAtABarrier)} calls Barrier.SignalAndWait(CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.SignalsAndWaitsAtABarrier)} calls Barrier.SignalAndWait(Int32, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.SignalsAndWaitsAtABarrier)} calls Barrier.SignalAndWait(TimeSpan, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForACountdownEvent)} calls CountdownEvent.Wait(CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForACountdownEvent)} calls CountdownEvent.Wait(Int32, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForACountdownEvent)} calls CountdownEvent.Wait(TimeSpan, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForAManualResetEventSlim)} calls ManualResetEventSlim.Wait(CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForAManualResetEventSlim)} calls ManualResetEventSlim.Wait(Int32, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForAManualResetEventSlim)} calls ManualResetEventSlim.Wait(TimeSpan, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForATask)} calls Task.Wait(CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForATask)} calls Task.Wait(Int32, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForATask)} calls Task.Wait(TimeSpan, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForATaskOfAResultInALambda)} calls Task.Wait(CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForAllTasks)} calls Task.WaitAll(IEnumerable<Task>, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForAllTasks)} calls Task.WaitAll(Task[], CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForAllTasks)} calls Task.WaitAll(Task[], Int32, CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForAnyTask)} calls Task.WaitAny(Task[], CancellationToken)",
            $"{member}.{nameof(CodeThatCallsEachWaitThatCanMissItsCancellation.WaitsForAnyTask)} calls Task.WaitAny(Task[], Int32, CancellationToken)"
         ]);
   }

   ///<summary>The types whose synchronous waits that take a <see cref="CancellationToken"/> wait on a <see cref="ManualResetEventSlim"/> that<br/>
   /// observes it, with the names of those waits.</summary>
   static readonly IReadOnlyList<(Type Type, string Wait)> WaitsThroughAManualResetEventSlim =
   [
      (typeof(ManualResetEventSlim), nameof(ManualResetEventSlim.Wait)),
      (typeof(Task), nameof(Task.Wait)),
      (typeof(Task), nameof(Task.WaitAll)),
      (typeof(Task), nameof(Task.WaitAny)),
      (typeof(CountdownEvent), nameof(CountdownEvent.Wait)),
      (typeof(Barrier), nameof(Barrier.SignalAndWait))
   ];

   static readonly IReadOnlySet<MethodInfo> WaitsThatCanMissTheirCancellation =
      WaitsThroughAManualResetEventSlim.SelectMany(it => it.Type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                                                           .Where(method => method.Name == it.Wait && method.GetParameters().Any(parameter => parameter.ParameterType == typeof(CancellationToken))))
                                       .ToHashSet();

   const BindingFlags DeclaredByTheType = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

   static List<string> CallsToAWaitThatCanMissItsCancellationIn(IEnumerable<Type> types) =>
   [
      .. types.SelectMany(type => type.GetMethods(DeclaredByTheType).Concat<MethodBase>(type.GetConstructors(DeclaredByTheType)))
              .SelectMany(method => method.MethodsItsBodyCalls()
                                          .OfType<MethodInfo>()
                                          .Where(WaitsThatCanMissTheirCancellation.Contains)
                                          .Select(wait => $"{method.TypeAndMemberItWasWrittenIn()} calls {wait.ReadableSignature()}"))
              .Distinct()
              .Order(StringComparer.Ordinal)
   ];
}

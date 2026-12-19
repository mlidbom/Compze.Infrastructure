using System.Reflection;
using System.Runtime.CompilerServices;
using Compze.Infrastructure.Tests.CodePolicies.Infrastructure;
using Compze.Must;
using Compze.Threading.Tasks;
using Compze.xUnitBDD;

namespace Compze.Infrastructure.Tests.CodePolicies;

///<summary>Enforces that this repository's libraries await through Compze.Threading's <c>caf()</c>, never through the BCL's<br/>
/// ConfigureAwait methods that caf replaces, as <c>.claude/rules/path-scoped/csharp-code.md</c> asks of every await in library code<br/>
/// that depends on Compze.Threading: those of <see cref="Task"/>, <see cref="Task{TResult}"/>, <see cref="ValueTask"/> and<br/>
/// <see cref="ValueTask{TResult}"/>, every overload, the one for the <see cref="IAsyncDisposable"/> of an <c>await using</c>, and those<br/>
/// for what an <c>await foreach</c> enumerates: of an <see cref="IAsyncEnumerable{T}"/>, and of the<br/>
/// <see cref="System.Runtime.CompilerServices.ConfiguredCancelableAsyncEnumerable{T}"/> that its <c>WithCancellation</c> gives.</summary>
///<remarks>Which libraries: every one, since every library of this repository depends on Compze.Threading.</remarks>
///<remarks>Why: <c>ConfigureAwait(false)</c> only declines to resume on a captured <see cref="SynchronizationContext"/>, so the code<br/>
/// after the await still runs on whatever thread completed the task, which may be a thread outside the thread pool whose owner never<br/>
/// meant to run it. caf resumes on the thread pool. CA2007 flags an await configured by nothing, but accepts<br/>
/// <c>ConfigureAwait(false)</c>, and without this policy the gap reopened once in Compze.</remarks>
///<remarks>How: it reads the compiled IL of every method of those libraries' assemblies, and fails on each call to one of those<br/>
/// ConfigureAwait methods, naming the member it was written in. So a ConfigureAwait in a doc comment or a string is no call, and a<br/>
/// call is found in a lambda, a local function and an async method alike. A call that isn't awaited where it is made, such as one<br/>
/// whose awaitable is returned, fails too: a configured awaitable has no use but to be awaited.</remarks>
public static partial class AwaitThroughCafPolicy
{
   [XF] public static void No_library_calls_a_ConfigureAwait_that_caf_replaces()
   {
      AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

      CallsToAConfigureAwaitThatCafReplacesIn(AppDomain.CurrentDomain.AllLibraryTypesOfThisRepository())
        .Must().SequenceEqual([]);
   }

   ///<summary>What the policy reaches: each of those ConfigureAwait methods, wherever the compiler puts the code that calls it, awaited<br/>
   /// or not. Without this, a change to how the compiler emits awaits could blind the policy, and it would pass having found nothing.</summary>
   [XF] public static void It_finds_each_call_to_a_ConfigureAwait_that_caf_replaces_in_any_member_whether_awaited_or_not()
   {
      var member = typeof(CodeThatCallsEachConfigureAwaitThatCafReplaces).FullName;
      CallsToAConfigureAwaitThatCafReplacesIn(typeof(CodeThatCallsEachConfigureAwaitThatCafReplaces).AndTheTypesNestedInIt())
        .Must().SequenceEqual([
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.AwaitsATaskConfiguredByOptions)} calls Task.ConfigureAwait(ConfigureAwaitOptions)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.AwaitsATaskOfAResultConfiguredByOptions)} calls Task<Int32>.ConfigureAwait(ConfigureAwaitOptions)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.AwaitsATaskOfAnAsyncMethod)} calls Task.ConfigureAwait(Boolean)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.AwaitsAValueTask)} calls ValueTask.ConfigureAwait(Boolean)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.AwaitsAValueTaskOfAResult)} calls ValueTask<Int32>.ConfigureAwait(Boolean)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.AwaitsInALambda)} calls Task.ConfigureAwait(Boolean)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.AwaitsInALocalFunction)} calls Task.ConfigureAwait(Boolean)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.DisposesInAnAwaitUsing)} calls TaskAsyncEnumerableExtensions.ConfigureAwait(IAsyncDisposable, Boolean)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.EnumeratesInAnAwaitForeach)} calls TaskAsyncEnumerableExtensions.ConfigureAwait(IAsyncEnumerable<Int32>, Boolean)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.EnumeratesWithACancellationTokenInAnAwaitForeach)} calls ConfiguredCancelableAsyncEnumerable<Int32>.ConfigureAwait(Boolean)",
            $"{member}.{nameof(CodeThatCallsEachConfigureAwaitThatCafReplaces.ReturnsATaskConfiguredButNotAwaited)} calls Task.ConfigureAwait(Boolean)"
         ]);
   }

   ///<summary>caf's own awaitables, which are built on the BCL's configured awaiters: each calls ConfigureAwait once, as it is<br/>
   /// constructed.</summary>
   static readonly IReadOnlySet<Type> CafsAwaitables = new HashSet<Type>
   {
      typeof(TaskAwaitableResumingOnTheThreadPool),
      typeof(TaskAwaitableResumingOnTheThreadPool<>),
      typeof(ValueTaskAwaitableResumingOnTheThreadPool),
      typeof(ValueTaskAwaitableResumingOnTheThreadPool<>),
      typeof(AsyncEnumerableResumingOnTheThreadPool<>)
   };

   ///<summary>The types whose ConfigureAwait methods caf replaces, each of them: the tasks', the one of what <c>WithCancellation</c><br/>
   /// gives an <c>await foreach</c>, and <see cref="TaskAsyncEnumerableExtensions"/>' for an <c>await using</c> and an<br/>
   /// <c>await foreach</c>.</summary>
   static readonly IReadOnlySet<Type> TypesWhoseConfigureAwaitCafReplaces = new HashSet<Type>
   {
      typeof(Task), typeof(Task<>), typeof(ValueTask), typeof(ValueTask<>), typeof(ConfiguredCancelableAsyncEnumerable<>), typeof(TaskAsyncEnumerableExtensions)
   };

   const BindingFlags DeclaredByTheType = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

   static List<string> CallsToAConfigureAwaitThatCafReplacesIn(IEnumerable<Type> types) =>
   [
      .. types.Where(type => !CafsAwaitables.Contains(type))
              .SelectMany(type => type.GetMethods(DeclaredByTheType).Concat<MethodBase>(type.GetConstructors(DeclaredByTheType)))
              .SelectMany(method => method.MethodsItsBodyCalls()
                                          .Where(IsAConfigureAwaitThatCafReplaces)
                                          .Select(configureAwait => $"{method.TypeAndMemberItWasWrittenIn()} calls {configureAwait.ReadableSignature()}"))
              .Distinct()
              .Order(StringComparer.Ordinal)
   ];

   static bool IsAConfigureAwaitThatCafReplaces(MethodBase method) =>
      method.Name == nameof(Task.ConfigureAwait) && TypesWhoseConfigureAwaitCafReplaces.Contains(GenericTypeDefinitionOf(method.DeclaringType!));

   static Type GenericTypeDefinitionOf(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;
}

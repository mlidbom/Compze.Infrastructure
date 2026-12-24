using System.Transactions;
using Compze.Infrastructure.Tests.Compilation;
using Compze.Must;

namespace Compze.Internals.TransactionsBX.Specifications;

///<summary>The synchronous forms are <see cref="TransactionScopeBX.Execute(Action,TransactionScopeOption)"/> and<br/>
/// <see cref="TransactionScopeBX.SuppressAmbient(Action)"/>, with those that return a result.</summary>
public class When_a_consumer_passes_work_to_a_synchronous_form_of_TransactionScopeBX
{
   static readonly LibraryConsumer Consumer = new("""
                                                  using System;
                                                  using System.IO;
                                                  using System.Threading.Tasks;
                                                  using System.Transactions;
                                                  using Compze.Internals.TransactionsBX;
                                                  """);

   public static TheoryData<string> AsyncWork =>
   [
      "async () => await Task.Yield()",
      "async () => { await Task.Yield(); return 42; }",
      "async () => { await Task.Yield(); throw new Exception(); }",
      "() => Task.Run(() => {})",
      "() => Task.FromResult(42)",
      "() => stream.DisposeAsync()",
      "() => ValueTask.FromResult(42)",
      "stream.DisposeAsync",
      "functionReturningATask"
   ];

   public static TheoryData<string> SynchronousWork =>
   [
      "() => {}",
      "() => 42",
      "() => (string?)null",
      "() => { throw new Exception(); }",
      "() => throw new Exception()",
      "stream.Dispose",
      "stream.ReadByte",
      "functionReturningAnInt"
   ];

   [Theory, MemberData(nameof(AsyncWork))]
   public void async_work_in_Execute_is_an_error_that_names_ExecuteAsync(string work) =>
      ErrorOf($"TransactionScopeBX.Execute({work});").Must().Contain("Use ExecuteAsync");

   [Theory, MemberData(nameof(AsyncWork))]
   public void async_work_in_Execute_given_a_TransactionScopeOption_is_an_error_that_names_ExecuteAsync(string work) =>
      ErrorOf($"TransactionScopeBX.Execute({work}, TransactionScopeOption.RequiresNew);").Must().Contain("Use ExecuteAsync");

   [Theory, MemberData(nameof(AsyncWork))]
   public void async_work_in_SuppressAmbient_is_an_error_that_names_SuppressAmbientAsync(string work) =>
      ErrorOf($"TransactionScopeBX.SuppressAmbient({work});").Must().Contain("Use SuppressAmbientAsync");

   [Theory, MemberData(nameof(SynchronousWork))]
   public void synchronous_work_compiles_without_warnings_in_each_form(string work) =>
      WarningsAndErrorsOf($"""
                           TransactionScopeBX.Execute({work});
                           TransactionScopeBX.Execute({work}, TransactionScopeOption.RequiresNew);
                           TransactionScopeBX.SuppressAmbient({work});
                           """).Must().BeEmpty();

   [Fact] public void work_whose_result_is_of_a_type_parameter_compiles_without_warnings() =>
      Consumer.Compile("static TResult Execute<TResult>(Func<TResult> work) => TransactionScopeBX.SuppressAmbient(() => TransactionScopeBX.Execute(work));")
              .WarningsAndErrors.Must().BeEmpty();

   static string ErrorOf(string statement) => WarningsAndErrorsOf(statement).Single();

   static IReadOnlyList<string> WarningsAndErrorsOf(string statements) =>
      Consumer.Compile($$"""static void Execute(Stream stream, Func<Task> functionReturningATask, Func<int> functionReturningAnInt) { {{statements}} }""").WarningsAndErrors;
}

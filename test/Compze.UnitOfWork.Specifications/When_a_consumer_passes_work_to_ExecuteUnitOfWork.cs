using Compze.Infrastructure.Tests.Compilation;
using Compze.Must;
using Xunit;

namespace Compze.UnitOfWork.Specifications;

public class When_a_consumer_passes_work_to_ExecuteUnitOfWork
{
   static readonly LibraryConsumer Consumer = new("""
                                                  using System;
                                                  using System.Threading.Tasks;
                                                  using Compze.DependencyInjection.Abstractions;
                                                  using Compze.UnitOfWork;
                                                  """);

   [Theory]
   [InlineData("async unitOfWork => await Task.Yield()")]
   [InlineData("async unitOfWork => { await Task.Yield(); return 42; }")]
   [InlineData("async unitOfWork => { await Task.Yield(); throw new Exception(); }")]
   [InlineData("unitOfWork => Task.Run(() => {})")]
   [InlineData("unitOfWork => Task.FromResult(unitOfWork.Id)")]
   [InlineData("unitOfWork => ValueTask.CompletedTask")]
   [InlineData("unitOfWork => ValueTask.FromResult(unitOfWork.Id)")]
   [InlineData("functionReturningATask")]
   public void async_work_is_an_error_that_names_ExecuteUnitOfWorkAsync(string work) =>
      WarningsAndErrorsOf(work).Single().Must().Contain("Use ExecuteUnitOfWorkAsync");

   [Theory]
   [InlineData("unitOfWork => {}")]
   [InlineData("unitOfWork => unitOfWork.Id")]
   [InlineData("unitOfWork => 42")]
   [InlineData("unitOfWork => (string?)null")]
   [InlineData("unitOfWork => { throw new Exception(); }")]
   [InlineData("unitOfWork => throw new Exception()")]
   [InlineData("functionReturningAnInt")]
   public void synchronous_work_compiles_without_warnings(string work) =>
      WarningsAndErrorsOf(work).Must().BeEmpty();

   [Fact] public void work_whose_result_is_of_a_type_parameter_compiles_without_warnings() =>
      Consumer.Compile("static TResult Execute<TResult>(IScopeFactory scopeFactory, Func<IUnitOfWorkResolver, TResult> work) => scopeFactory.ExecuteUnitOfWork(work);")
              .WarningsAndErrors.Must().BeEmpty();

   static IReadOnlyList<string> WarningsAndErrorsOf(string work) =>
      Consumer.Compile($$"""
                         static void Execute(IScopeFactory scopeFactory, Func<IUnitOfWorkResolver, Task> functionReturningATask, Func<IUnitOfWorkResolver, int> functionReturningAnInt) =>
                            scopeFactory.ExecuteUnitOfWork({{work}});
                         """).WarningsAndErrors;
}

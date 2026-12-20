using System.Transactions;
using Compze.DependencyInjection.Abstractions;
using Compze.Internals.UnitOfWork;
using Compze.Must;
using Compze.UnitOfWork.Specifications.Infrastructure;
using static Compze.Must.MustActions;

namespace Compze.UnitOfWork.Specifications;

public class When_participating_in_a_unit_of_work
{
   [DependencyInjectionContainerMatrix]
   public void without_an_ambient_transaction_there_is_no_current_id_and_joining_fails()
   {
      using var container = CreateContainer();
      using var scope = container.ScopeFactory.BeginScope();

      UnitOfWorkId.Current.Must().BeNull();
      Invoking(() => IUnitOfWorkResolver.JoinAmbientTransaction(scope.Resolver)).Must().Throw<InvalidOperationException>();
   }

   [DependencyInjectionContainerMatrix]
   public void joining_a_callers_transaction_gives_its_current_id_without_taking_over_management()
   {
      using var container = CreateContainer();
      using var scope = container.ScopeFactory.BeginScope();
      using var transaction = new TransactionScope();

      var participant = IUnitOfWorkResolver.JoinAmbientTransaction(scope.Resolver);

      UnitOfWorkId.Current.Must().Be(participant.Id);
      IUnitOfWorkResolver.FindManaging(Transaction.Current!).Must().BeNull();
      transaction.Complete();
   }

   [DependencyInjectionContainerMatrix]
   public void the_runner_provides_the_managing_resolver_and_its_id_is_current_only_during_the_transaction()
   {
      using var container = CreateContainer();

      container.ScopeFactory.ExecuteUnitOfWork(unitOfWork =>
      {
         IUnitOfWorkResolver.FindManaging(Transaction.Current!).Must().Be(unitOfWork);
         UnitOfWorkId.Current.Must().Be(unitOfWork.Id);
      });

      UnitOfWorkId.Current.Must().BeNull();
   }

   [DependencyInjectionContainerMatrix]
   public void the_runner_throws_a_reported_failure_after_the_remaining_commit_handlers_have_run()
   {
      using var container = CreateContainer();
      var failure = new InvalidOperationException("Failed after commit");
      var reported = false;
      var nextHandlerRan = false;

      Invoking(() => container.ScopeFactory.ExecuteUnitOfWork(unitOfWork =>
      {
         unitOfWork.OnCommittedSuccessfully(() => reported = unitOfWork.Id.TryReportPostCommitFailure(failure));
         unitOfWork.OnCommittedSuccessfully(() => nextHandlerRan = true);
      })).Must().Throw<InvalidOperationException>().Which.Must().Be(failure);

      reported.Must().BeTrue();
      nextHandlerRan.Must().BeTrue();
   }

   static IDependencyInjectionContainer CreateContainer() => DependencyInjectionContainerFactory.CreateContainerBuilder().Build();
}

using System.Transactions;
using Compze.Must;
using Compze.Threading;
using Compze.Threading.Testing;

namespace Compze.Internals.TransactionsBX.Specifications;

public class When_work_is_started_with_SuppressAmbientAsync_and_left_running_past_the_callers_transaction : IAsyncLifetime
{
   static readonly WaitTimeout Timeout = WaitTimeout.Seconds(10);

   Transaction? _ambientInTheCallerAfterStartingTheWork;
   Transaction? _ambientInTheWorkBeforeTheCommit;
   Transaction? _ambientInTheWorkAfterTheCommit;

   public async ValueTask InitializeAsync()
   {
      var theCallersTransactionHasCommitted = IThreadGate.NewClosed(Timeout, "TheCallersTransactionHasCommitted");
      Task work = null!;

      TransactionScopeBX.Execute(() =>
      {
         work = TransactionScopeBX.SuppressAmbientAsync(() => Task.Run(() =>
         {
            _ambientInTheWorkBeforeTheCommit = Transaction.Current;
            theCallersTransactionHasCommitted.AwaitPassThrough();
            _ambientInTheWorkAfterTheCommit = Transaction.Current;
         }));
         _ambientInTheCallerAfterStartingTheWork = Transaction.Current;
      });

      theCallersTransactionHasCommitted.Open();
      await work;
   }

   public ValueTask DisposeAsync() => ValueTask.CompletedTask;

   [Fact] public void the_caller_still_has_its_transaction_after_starting_the_work() => _ambientInTheCallerAfterStartingTheWork.Must().NotBeNull();
   [Fact] public void the_work_has_no_ambient_transaction_before_the_commit() => _ambientInTheWorkBeforeTheCommit.Must().BeNull();
   [Fact] public void the_work_has_no_ambient_transaction_after_the_commit() => _ambientInTheWorkAfterTheCommit.Must().BeNull();
}

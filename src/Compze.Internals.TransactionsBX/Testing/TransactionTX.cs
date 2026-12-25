using System.Transactions;
using Compze.Internals.TransactionsBX._private;

namespace Compze.Internals.TransactionsBX.Testing;

public static class TransactionTX
{
   extension(Transaction @this)
   {
      public void FailOnPrepare(Exception? exception = null) =>
         @this.AddPrepareTasks(() =>
         {
            if(exception != null) throw exception;
            else throw new Exception($"{nameof(TransactionTX)}.{nameof(FailOnPrepare)}");
         });
   }
}

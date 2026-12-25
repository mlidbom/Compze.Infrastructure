using System.Transactions;
using Compze.SystemBX.CollectionsBX.GenericBX;
using Compze.Threading.ResourceAccess;

namespace Compze.Internals.TransactionsBX._private;

static class VolatileLambdaTransactionParticipantBX
{
   static readonly IThreadShared<Dictionary<string, VolatileLambdaTransactionParticipant>> Participants = IThreadShared.New(new Dictionary<string, VolatileLambdaTransactionParticipant>());

   extension(Transaction @this)
   {
      public Transaction AddPrepareTasks(params Action[] actions) => @this.UseParticipant(part => part.AddPrepareTasks(actions));

      Transaction UseParticipant(Action<VolatileLambdaTransactionParticipant> action)
      {
         Participants.Locked(participants =>
         {
            var participant = participants.GetOrAdd(@this.TransactionInformation.LocalIdentifier,
                                                    () =>
                                                    {
                                                       var createdParticipant = new VolatileLambdaTransactionParticipant(
                                                          onCommit: () => Participants.Locked(parts => parts.Remove(@this.TransactionInformation.LocalIdentifier)),
                                                          onRollback: () => Participants.Locked(parts => parts.Remove(@this.TransactionInformation.LocalIdentifier)));
                                                       createdParticipant.EnsureEnlistedInAnyAmbientTransaction();
                                                       return createdParticipant;
                                                    });

            action(participant);
         });
         return @this;
      }
   }
}

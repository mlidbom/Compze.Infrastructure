using JetBrains.Annotations;

namespace Compze.Serialization.Testing.Specifications.TheConsumersDomain;

///<summary>What the consumer's queue stores of a <typeparamref name="TChore"/>: the chore, with when it is due.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] //Its members are read and written by Compze's serializer.
sealed class QueuedChore<TChore>(TChore chore, DateTimeOffset dueAt) where TChore : IChore
{
   public TChore Chore { get; } = chore;
   public DateTimeOffset DueAt { get; } = dueAt;
}

using Compze.Serialization.Testing.Specifications.TheConsumersDomain;
using Compze.TypeIdentifiers;

namespace Compze.Serialization.Testing.Specifications;

///<summary>The consumer lists a chore as its queue stores it, in a <see cref="QueuedChore{TChore}"/>, as an endpoint stores a tevent in a wrapper.</summary>
public class When_a_value_is_listed_in_a_generic_wrapper : Given_a_consumers_serialization_samples
{
   readonly string _failure;
   public When_a_value_is_listed_in_a_generic_wrapper() => _failure = GetFailureMessage(CheckQueuedChores);

   void CheckQueuedChores() =>
      CreateSamples(requireSampleOf: type => type == typeof(FeedTheCat))
        .Sample(FeedingTomFish)
        .Sample(new QueuedChore<FeedTheCat>(FeedingTomFish, dueAt: new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero)))
        .AssertEachReadsBack();

   [XF] public void the_check_fails_storing_a_sample_of_the_wrapper_and_of_the_value_listed_alone() => _failure.Must().Contain("- QueuedChore.").Contain("- FeedTheCat.");

   [XF] public void the_sample_is_known_by_the_TypeIds_of_the_wrapper_and_the_value() =>
      ReadSample("QueuedChore")["StoredAs"]!.GetValue<string>()
                                            .Must().Be(new TypeMapBuilder().MapTypesFromAssemblyContaining<FeedTheCat>().Build().GetId(typeof(QueuedChore<FeedTheCat>)).CanonicalString);

   public class and_the_check_runs_again : When_a_value_is_listed_in_a_generic_wrapper
   {
      [XF] public void it_passes() => CheckQueuedChores();

      [XF] public void it_reads_the_wrappers_sample_back_also_when_only_the_value_alone_is_listed() =>
         CreateSamples(requireSampleOf: type => type == typeof(FeedTheCat)).Sample(FeedingTomFish).AssertEachReadsBack();
   }
}

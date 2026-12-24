using Compze.Serialization.Testing.Specifications.TheConsumersDomain;

namespace Compze.Serialization.Testing.Specifications;

public class When_a_class_that_requires_a_sample_has_no_value_listed : Given_a_consumers_serialization_samples
{
   readonly string _failure;
   public When_a_class_that_requires_a_sample_has_no_value_listed() => _failure = GetFailureMessage(() => CreateSamples().Sample(FeedingTomFish).AssertEachReadsBack());

   [XF] public void the_check_fails_naming_each_class_with_no_value_listed() =>
      _failure.Must().Contain("with no value listed").Contain($"- {typeof(Cat).FullName}").Contain($"- {typeof(TakeTheCatToTheVet).FullName}").NotContain($"- {typeof(FeedTheCat).FullName}");

   public class and_a_specification_requires_no_sample_of_it : When_a_class_that_requires_a_sample_has_no_value_listed
   {
      [XF] public void the_check_passes() => CreateSamples(requireSampleOf: type => type == typeof(FeedTheCat)).Sample(FeedingTomFish).AssertEachReadsBack();
   }
}

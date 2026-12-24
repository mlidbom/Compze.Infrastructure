using Compze.Serialization.Testing.Specifications.TheConsumersDomain;
using Compze.TypeIdentifiers;

namespace Compze.Serialization.Testing.Specifications;

public class When_no_sample_is_stored_yet : Given_a_consumers_serialization_samples
{
   readonly string _failure;

   public When_no_sample_is_stored_yet() => _failure = GetCheckFailureMessage();

   [XF] public void it_stores_a_sample_of_each_value_listed_in_a_file_named_by_its_class() =>
      GetStoredSampleNames().Must().SequenceEqual(["Cat", "FeedTheCat", "TakeTheCatToTheVet"]);

   [XF] public void the_check_fails_listing_the_samples_it_stored_so_that_they_are_committed() =>
      _failure.Must().Contain("Stored new").Contain("Cat.").Contain("FeedTheCat.");

   [XF] public void a_sample_of_a_value_listed_stored_as_another_class_is_known_by_the_TypeId_of_that_class() =>
      ReadSample("Cat")["StoredAs"]!.GetValue<string>().Must().Be("3bce592f-9c4a-4918-a4f2-161019d050e9, 0");

   [XF] public void a_sample_of_a_value_listed_as_what_it_is_is_known_by_the_TypeId_of_its_class() =>
      ReadSample("FeedTheCat")["StoredAs"]!.GetValue<string>()
                                                  .Must().Be(new TypeMapBuilder().MapTypesFromAssemblyContaining<FeedTheCat>().Build()
                                                                                 .GetId(typeof(FeedTheCat)).CanonicalString);

   [XF] public void a_sample_holds_the_json_Compzes_serializer_wrote() =>
      ReadSample("FeedTheCat")["Stored"]!["Food"]!.GetValue<string>().Must().Be("fish");

   [XF] public void a_sample_records_the_serialized_data_versions_the_build_declares() =>
      ReadSample("FeedTheCat")["SerializedDataVersions"]!.ToJsonString().Must().Be($$"""{"{{typeof(FeedTheCat).Assembly.GetName().Name}}":2}""");

   public class and_the_check_runs_again : When_no_sample_is_stored_yet
   {
      [XF] public void it_passes_storing_no_more_samples()
      {
         CheckSamples();
         GetStoredSampleNames().Must().HaveCount(3);
      }
   }
}

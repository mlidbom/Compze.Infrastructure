using Compze.Serialization.Testing.Specifications.TheConsumersDomain;

namespace Compze.Serialization.Testing.Specifications;

public class When_the_stored_classes_are_named_by_their_assembly_and_no_type_ids_are_declared : Given_a_consumers_serialization_samples
{
   readonly string _failure;

   public When_the_stored_classes_are_named_by_their_assembly_and_no_type_ids_are_declared() =>
      _failure = GetFailureMessage(() => ISerializationSamples.FromFolder(SamplesFolder.FullName, [typeof(Cat).Assembly], requireSampleOf: type => type == typeof(CatSnapshot) || type.IsAssignableTo(typeof(IChore)))
                                                              .Sample(TomsSnapshot, storedAs: "cat")
                                                              .AssertEachReadsBack());

   [XF] public void it_stores_a_sample_of_the_snapshot_which_needs_no_type_id() => GetStoredSampleNames().Must().SequenceEqual(["cat"]);

   [XF] public void the_sample_records_no_serialized_data_versions_as_no_assembly_of_the_type_map_declares_one() =>
      ReadSample("cat").ContainsKey("SerializedDataVersions").Must().BeFalse();

   [XF] public void the_check_fails_naming_each_class_of_the_assembly_with_no_value_listed() =>
      _failure.Must().Contain(typeof(FeedTheCat).FullName!).Contain(typeof(TakeTheCatToTheVet).FullName!);
}

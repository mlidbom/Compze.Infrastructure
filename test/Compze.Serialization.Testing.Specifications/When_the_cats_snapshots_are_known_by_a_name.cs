using Compze.Serialization.Testing.Specifications.TheConsumersDomain;

namespace Compze.Serialization.Testing.Specifications;

///<summary>The consumer lists Tom's snapshot stored as <c>cat</c>, a name it gave the class, such as that of a folder of the cats' files.</summary>
public class When_the_cats_snapshots_are_known_by_a_name : Given_a_consumers_serialization_samples
{
   readonly string _failure;
   public When_the_cats_snapshots_are_known_by_a_name() => _failure = GetFailureMessage(CheckCats);

   void CheckCats() => CreateSamples(requireSampleOf: type => type == typeof(CatSnapshot)).Sample(TomsSnapshot, storedAs: "cat").AssertEachReadsBack();

   [XF] public void the_check_fails_storing_a_sample_of_the_snapshot() => _failure.Must().Contain("Stored new").Contain("- cat.");
   [XF] public void the_sample_is_stored_in_a_file_named_by_the_name() => GetStoredSampleNames().Must().SequenceEqual(["cat"]);
   [XF] public void the_sample_is_known_by_the_name() => ReadSample("cat")["StoredAs"]!.GetValue<string>().Must().Be("cat");
   [XF] public void the_value_counts_as_one_of_its_own_class() => _failure.Must().NotContain("with no value listed");

   public class and_the_check_runs_again : When_the_cats_snapshots_are_known_by_a_name
   {
      [XF] public void it_passes() => CheckCats();
   }

   public class and_the_check_then_lists_the_cats_snapshots_under_another_name : When_the_cats_snapshots_are_known_by_a_name
   {
      readonly string _listedAsKittenFailure;
      public and_the_check_then_lists_the_cats_snapshots_under_another_name() =>
         _listedAsKittenFailure = GetFailureMessage(() => CreateSamples(requireSampleOf: _ => false).Sample(TomsSnapshot, storedAs: "kitten").AssertEachReadsBack());

      [XF] public void the_check_fails_as_no_value_is_listed_stored_as_the_samples_name() => _listedAsKittenFailure.Must().Contain("Don't read back").Contain("no value is listed stored as cat");
   }

   public class and_the_name_has_a_comma_in_it_as_a_type_id_has : When_the_cats_snapshots_are_known_by_a_name
   {
      [XF] public void listing_the_value_is_rejected() =>
         Invoking(() => CreateSamples().Sample(TomsSnapshot, storedAs: "cat, tom")).Must().Throw<ArgumentException>().Which.Message.Must().Contain("has a comma in it");
   }
}

using Compze.Serialization.Testing.Specifications.TheConsumersDomain;

namespace Compze.Serialization.Testing.Specifications;

///<summary>The consumer declares the assembly of the cats and the chores as one of types that aren't its own, and lists feeding Tom.</summary>
public class When_the_assembly_of_the_stored_classes_is_declared_as_foreign : Given_a_consumers_serialization_samples
{
   readonly string _failure;
   public When_the_assembly_of_the_stored_classes_is_declared_as_foreign() =>
      _failure = GetFailureMessage(() => ISerializationSamples.FromFolder(SamplesFolder.FullName, declareTypes: types => types, IsStored, declareForeignTypes: types => types.MapTypesFromAssemblyContaining<FeedTheCat>())
                                                              .Sample(FeedingTomFish)
                                                              .AssertEachReadsBack());

   [XF] public void its_types_are_known_by_their_TypeIds() => _failure.Must().Contain("Stored new").Contain("- FeedTheCat.");
   [XF] public void no_sample_is_required_of_its_classes() => _failure.Must().NotContain("with no value listed");
}

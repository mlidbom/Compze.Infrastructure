using Compze.Serialization.Testing.Specifications.TheConsumersDomain;

namespace Compze.Serialization.Testing.Specifications;

public class When_a_classes_snapshots_are_listed_by_its_TypeId_and_its_assembly_is_declared_to_no_type_map : Given_a_consumers_serialization_samples
{
   readonly string _failure;

   public When_a_classes_snapshots_are_listed_by_its_TypeId_and_its_assembly_is_declared_to_no_type_map() =>
      _failure = GetFailureMessage(() => ISerializationSamples.FromFolder(SamplesFolder.FullName, [typeof(Cat).Assembly], IsStored).Sample(TomsSnapshot, storedAs: typeof(Cat)));

   [XF] public void listing_it_fails_naming_the_class() => _failure.Must().Contain(typeof(Cat).FullName!);

   [XF] public void the_failure_says_to_map_the_class_and_declare_its_assembly() =>
      _failure.Must().Contain($"map.Map<{nameof(Cat)}>").Contain($"MapTypesFromAssemblyContaining<{nameof(Cat)}>");

   [XF] public void the_failure_says_that_a_name_will_do_instead() => _failure.Must().Contain("storedAs: \"");
}

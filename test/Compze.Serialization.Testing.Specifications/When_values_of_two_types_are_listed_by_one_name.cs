using Compze.Serialization.Testing.Specifications.TheConsumersDomain;

namespace Compze.Serialization.Testing.Specifications;

public class When_values_of_two_types_are_listed_by_one_name : Given_a_consumers_serialization_samples
{
   [XF] public void listing_the_second_fails_naming_both_types() =>
      Invoking(() => CreateSamples().Sample(TomsSnapshot, storedAs: "cat").Sample(new Toy("ball", squeak: "eek"), storedAs: "cat"))
        .Must().Throw<ArgumentException>().Which.Message.Must().Contain("stored as cat").Contain(typeof(CatSnapshot).FullName!).Contain(typeof(Toy).FullName!);
}

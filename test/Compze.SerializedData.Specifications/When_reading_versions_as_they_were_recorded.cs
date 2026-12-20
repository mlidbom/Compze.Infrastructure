using static Compze.Must.MustActions;

namespace Compze.SerializedData.Specifications;

///<summary><see cref="SerializedDataVersions.From"/>, as of versions read from where they were recorded, such as a domain database.</summary>
public class When_reading_versions_as_they_were_recorded
{
   [XF] public void each_assembly_is_at_its_recorded_version() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 14), KeyValuePair.Create("Orders.Tapi", 3)])
                            .ByAssemblyName.Must().SequenceEqual([KeyValuePair.Create("Orders.Domain", 14), KeyValuePair.Create("Orders.Tapi", 3)]);

   [XF] public void an_assembly_at_version_0_is_not_listed() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 0)]).ByAssemblyName.Must().BeEmpty();

   [XF] public void an_assembly_that_is_not_listed_is_at_version_0() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 14)]).GetVersion(typeof(Uri).Assembly).Must().Be(0);

   [XF] public void the_version_of_an_assembly_is_found_by_its_name() =>
      SerializedDataVersions.From([KeyValuePair.Create("Compze.SerializedData.Specifications", 7)])
                            .GetVersion(typeof(When_reading_versions_as_they_were_recorded).Assembly).Must().Be(7);

   [XF] public void a_version_below_0_is_refused() =>
      Invoking(() => SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", -1)])).Must().Throw<ArgumentOutOfRangeException>();

   [XF] public void an_assembly_recorded_twice_is_refused() =>
      Invoking(() => SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 14), KeyValuePair.Create("Orders.Domain", 15)]))
        .Must().Throw<ArgumentException>();
}

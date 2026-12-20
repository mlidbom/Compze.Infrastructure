namespace Compze.SerializedData.Specifications;

///<summary><see cref="SerializedDataVersions.ToString"/>, which messages that name versions use.</summary>
public class When_writing_versions_as_text
{
   [XF] public void each_assembly_is_written_with_its_version_in_the_order_of_their_names() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Tapi", 3), KeyValuePair.Create("Orders.Domain", 14)])
                            .ToString().Must().Be("Orders.Domain 14, Orders.Tapi 3");

   [XF] public void Zero_is_every_assembly_at_version_0() => SerializedDataVersions.Zero.ToString().Must().Be("every assembly at version 0");
}

namespace Compze.SerializedData.Specifications;

///<summary>The equality of <see cref="SerializedDataVersions"/>: equal when every assembly is at the same version in both.</summary>
public class When_comparing_versions
{
   static SerializedDataVersions DomainAt14AndTapiAt3() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 14), KeyValuePair.Create("Orders.Tapi", 3)]);

   static SerializedDataVersions TapiAt3AndDomainAt14() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Tapi", 3), KeyValuePair.Create("Orders.Domain", 14)]);

   [XF] public void the_same_versions_given_in_another_order_are_equal() => TapiAt3AndDomainAt14().Must().Be(DomainAt14AndTapiAt3());

   [XF] public void the_same_versions_given_in_another_order_have_the_same_hash_code() =>
      TapiAt3AndDomainAt14().GetHashCode().Must().Be(DomainAt14AndTapiAt3().GetHashCode());

   [XF] public void another_version_of_one_assembly_is_not_equal() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 15), KeyValuePair.Create("Orders.Tapi", 3)])
                            .Must().NotBe(DomainAt14AndTapiAt3());

   [XF] public void one_assembly_fewer_is_not_equal() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 14)]).Must().NotBe(DomainAt14AndTapiAt3());

   [XF] public void an_assembly_listed_at_version_0_equals_one_not_listed() =>
      SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 14), KeyValuePair.Create("Orders.Tapi", 0)])
                            .Must().Be(SerializedDataVersions.From([KeyValuePair.Create("Orders.Domain", 14)]));

   [XF] public void versions_that_list_no_assembly_equal_Zero() =>
      SerializedDataVersions.From([]).Must().Be(SerializedDataVersions.Zero);

   [XF] public void no_versions_equal_null() => DomainAt14AndTapiAt3().Equals(null).Must().BeFalse();
}

using Compze.SerializedData;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary><see cref="ICompzeSerializer.At"/> at the versions this assembly declares: every declaration is of that version or an earlier<br/>
/// one, so it serializes as the serializer <see cref="ICompzeSerializer.For"/> gives does.</summary>
public class When_serializing_at_the_versions_the_build_declares : SerializerAtVersionsTest
{
   readonly ICompzeSerializer _atTheBuildsVersions =
      ICompzeSerializer.At(SerializedDataVersions.FromAssemblies([typeof(SerializerAtVersionsTest).Assembly]), TypeMap);

   readonly When_members_set_through_a_constructor_were_renamed.ReceiptSnapshot _receipt = new(Guid.Parse("0e5c1c55-9f24-4a39-8f43-5b3e2d0f4a77"), true, null);

   [XF] public void a_value_is_written_as_the_serializer_For_gives_writes_it() =>
      _atTheBuildsVersions.Serialize(_receipt).Must().Be(Serializer.Serialize(_receipt));

   [XF] public void what_the_serializer_For_gives_wrote_is_read_back_whole() =>
      _atTheBuildsVersions.Serialize(_atTheBuildsVersions.Deserialize<When_members_set_through_a_constructor_were_renamed.ReceiptSnapshot>(Serializer.Serialize(_receipt)))
                          .Must().Be(Serializer.Serialize(_receipt));

   [XF] public void a_renamed_members_previous_name_is_refused() =>
      Invoking(() => _atTheBuildsVersions.Deserialize<When_a_member_was_renamed_twice.Receipt>("""{ "Approved": true }""")).Must().Throw<Exception>();

   [XF] public void a_member_removed_in_the_build_s_version_or_before_is_refused() =>
      Invoking(() => _atTheBuildsVersions.Deserialize<When_a_member_was_removed.Order>("""{ "Total": 100, "Discount": 30 }""")).Must().Throw<Exception>();
}

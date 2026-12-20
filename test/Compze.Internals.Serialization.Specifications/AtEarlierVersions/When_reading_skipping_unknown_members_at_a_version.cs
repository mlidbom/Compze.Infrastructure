namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary><see cref="ICompzeSerializer.SkippingUnknownMembersAt"/>: as the migrator of an endpoint's inbox reads a tevent that another<br/>
/// endpoint published at an earlier version.</summary>
public class When_reading_skipping_unknown_members_at_a_version : SerializerAtVersionsTest
{
   readonly When_a_member_was_renamed_twice.Receipt _read =
      SkippingUnknownMembersAtVersion(8).Deserialize<When_a_member_was_renamed_twice.Receipt>("""{ "Kept": true, "Unheard": 1 }""");

   [XF] public void a_renamed_member_is_read_as_its_name_at_that_version() => _read.Accepted.Must().BeTrue();

   [XF] public void a_member_the_type_doesnt_have_is_skipped() => _read.Must().NotBeNull();

   [XF] public void a_member_removed_in_a_later_version_is_skipped() =>
      SkippingUnknownMembersAtVersion(13).Deserialize<When_a_member_was_removed.Order>("""{ "Total": 100, "Discount": 30 }""").Total.Must().Be(100);
}

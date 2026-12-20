using Compze.SerializedData;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>Members that the reader sets through the type's constructor, renamed in version 1: <c>Offer</c>, <c>Kept</c> and <c>WhyRefused</c><br/>
/// before it, as they were stored.</summary>
public class When_members_set_through_a_constructor_were_renamed : SerializerAtVersionsTest
{
   static readonly Guid TheMessage = Guid.Parse("4f9c0a8e-0d6b-4e57-9d61-2b8a9e0f3c11");
   static readonly string StoredBeforeTheRenames = $$"""{ "Offer": "{{TheMessage}}", "Kept": false, "WhyRefused": "late" }""";
   static readonly string StoredAfterTheRenames = $$"""{ "MessageId": "{{TheMessage}}", "Accepted": false, "RefusalReason": "late" }""";

   public sealed class ReceiptSnapshot
   {
      public ReceiptSnapshot(Guid messageId, bool accepted, string? refusalReason)
      {
         MessageId = messageId;
         Accepted = accepted;
         RefusalReason = refusalReason;
      }

      [RenamedFrom("Offer", version: 1)] public Guid MessageId { get; }
      [RenamedFrom("Kept", version: 1)] public bool Accepted { get; }
      [RenamedFrom("WhyRefused", version: 1)] public string? RefusalReason { get; }
   }

   public sealed record PositionalReceiptSnapshot(
      [property: RenamedFrom("Offer", version: 1)] Guid MessageId,
      [property: RenamedFrom("Kept", version: 1)] bool Accepted,
      [property: RenamedFrom("WhyRefused", version: 1)] string? RefusalReason);

   public class of_a_class_read_at_version_0 : When_members_set_through_a_constructor_were_renamed
   {
      readonly ReceiptSnapshot _read = AtVersion(0).Deserialize<ReceiptSnapshot>(StoredBeforeTheRenames);

      [XF] public void the_first_is_read_from_its_previous_name() => _read.MessageId.Must().Be(TheMessage);
      [XF] public void the_second_is_read_from_its_previous_name() => _read.Accepted.Must().BeFalse();
      [XF] public void the_third_is_read_from_its_previous_name() => _read.RefusalReason.Must().Be("late");
      [XF] public void it_is_written_by_the_serializer_For_gives_with_the_current_names() =>
         Serializer.Serialize(_read).Must().Be($$"""
                                                {
                                                  "MessageId": "{{TheMessage}}",
                                                  "Accepted": false,
                                                  "RefusalReason": "late"
                                                }
                                                """);
   }

   public class of_a_positional_record_read_at_version_0 : When_members_set_through_a_constructor_were_renamed
   {
      [XF] public void every_member_is_read_from_its_previous_name() =>
         AtVersion(0).Deserialize<PositionalReceiptSnapshot>(StoredBeforeTheRenames).Must().Be(new PositionalReceiptSnapshot(TheMessage, false, "late"));
   }

   public class read_by_the_serializer_For_gives : When_members_set_through_a_constructor_were_renamed
   {
      [XF] public void the_current_names_are_read() =>
         Serializer.Deserialize<PositionalReceiptSnapshot>(StoredAfterTheRenames).Must().Be(new PositionalReceiptSnapshot(TheMessage, false, "late"));

      [XF] public void the_previous_names_are_refused() =>
         Invoking(() => Serializer.Deserialize<PositionalReceiptSnapshot>(StoredBeforeTheRenames)).Must().Throw<Exception>();
   }
}

using Compze.SerializedData;
using JetBrains.Annotations;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>A member <c>Discount</c>, removed from a type in version 14: what was stored before it still holds <c>Discount</c>.</summary>
public class When_a_member_was_removed : SerializerAtVersionsTest
{
   [RemovedMember("Discount", version: 14)]
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class Order
   {
      public int Total { get; set; }
   }

   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class GiftOrder : Order
   {
      public string Recipient { get; set; } = "";
   }

   [RemovedMember("Discount", version: 14)]
   public sealed class RemovedFromAnOrderOfAConstructor
   {
      public RemovedFromAnOrderOfAConstructor(int total) => Total = total;
      public int Total { get; }
   }

   const string StoredWithADiscount = """{ "Total": 100, "Discount": 30 }""";

   public class at_version_13 : When_a_member_was_removed
   {
      readonly ICompzeSerializer _serializer = AtVersion(13);

      [XF] public void the_stored_member_is_skipped_and_the_rest_read() => _serializer.Deserialize<Order>(StoredWithADiscount).Total.Must().Be(100);
      [XF] public void it_is_skipped_by_a_type_derived_from_the_one_it_was_removed_from() =>
         _serializer.Deserialize<GiftOrder>("""{ "Total": 100, "Discount": 30, "Recipient": "Kana" }""").Recipient.Must().Be("Kana");
      [XF] public void it_is_skipped_by_a_type_read_through_its_constructor() =>
         _serializer.Deserialize<RemovedFromAnOrderOfAConstructor>(StoredWithADiscount).Total.Must().Be(100);
      [XF] public void it_is_not_written() => _serializer.Serialize(new Order { Total = 100 }).Must().NotContain("Discount");
   }

   public class at_version_14 : When_a_member_was_removed
   {
      [XF] public void the_stored_member_is_refused_as_one_the_type_doesnt_have() =>
         Invoking(() => AtVersion(14).Deserialize<Order>(StoredWithADiscount)).Must().Throw<Exception>().Which.Message.Must().Contain("Discount");
   }

   public class by_the_serializer_For_gives : When_a_member_was_removed
   {
      [XF] public void the_stored_member_is_refused_as_one_the_type_doesnt_have() =>
         Invoking(() => Serializer.Deserialize<Order>(StoredWithADiscount)).Must().Throw<Exception>().Which.Message.Must().Contain("Discount");
   }
}

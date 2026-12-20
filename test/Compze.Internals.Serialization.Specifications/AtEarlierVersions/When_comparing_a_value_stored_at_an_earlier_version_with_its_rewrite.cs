using JetBrains.Annotations;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary><see cref="IStoredJson.At"/>: a value stored at an earlier version, read at that version and written again by the serializer<br/>
/// <see cref="ICompzeSerializer.For"/> gives, with the names of today's types, as a migration rewrites it.</summary>
public class When_comparing_a_value_stored_at_an_earlier_version_with_its_rewrite : SerializerAtVersionsTest
{
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class ReceiptHolder
   {
      public When_a_member_was_renamed_twice.Receipt Receipt { get; set; } = new();
      public string Holder { get; set; } = "";
   }

   static IStoredJson StoredAt(int version) => IStoredJson.At(ThisAssemblyAt(version), TypeMap, _ => false);

   static readonly ICompzeSerializer TheBuildsSerializer = ICompzeSerializer.For(TypeMap);

   static string Rewritten<TValue>(int storedAt, string stored) => TheBuildsSerializer.Serialize(AtVersion(storedAt).Deserialize<TValue>(stored)!);

   const string ReceiptStoredAt8 = """{ "Receipt": { "Kept": true }, "Holder": "Kana" }""";
   const string OrderStoredAt13 = """{ "Total": 100, "Discount": 30 }""";

   [XF] public void a_rewrite_with_a_renamed_members_current_name_loses_nothing() =>
      StoredAt(8).DescribeLosses(typeof(ReceiptHolder), ReceiptStoredAt8, Rewritten<ReceiptHolder>(8, ReceiptStoredAt8)).Must().BeEmpty();

   [XF] public void a_rewrite_that_lost_a_renamed_members_value_loses_it_at_its_stored_path() =>
      StoredAt(8).DescribeLosses(typeof(ReceiptHolder), ReceiptStoredAt8, """{ "Receipt": { "Accepted": false }, "Holder": "Kana" }""")
                 .Must().SequenceEqual(["Receipt.Kept: stored true, read back false"]);

   [XF] public void compared_as_stored_at_the_build_s_versions_the_renamed_member_is_lost() =>
      IStoredJson.For(TypeMap, isNoneType: _ => false)
                 .DescribeLosses(typeof(ReceiptHolder), ReceiptStoredAt8, Rewritten<ReceiptHolder>(8, ReceiptStoredAt8))
                 .Must().SequenceEqual(["Receipt.Kept: stored true, read back nothing"]);

   [XF] public void a_member_removed_in_a_later_version_is_no_loss() =>
      StoredAt(13).DescribeLosses(typeof(When_a_member_was_removed.Order), OrderStoredAt13, Rewritten<When_a_member_was_removed.Order>(13, OrderStoredAt13))
                  .Must().BeEmpty();

   public class read_skipping_unknown_members : When_comparing_a_value_stored_at_an_earlier_version_with_its_rewrite
   {
      const string StoredWithAMemberTheTypeDoesntHave = """{ "Receipt": { "Kept": true, "Unheard": 1 }, "Holder": "Kana" }""";

      readonly string _rewritten =
         TheBuildsSerializer.Serialize(SkippingUnknownMembersAtVersion(8).Deserialize<ReceiptHolder>(StoredWithAMemberTheTypeDoesntHave));

      [XF] public void a_member_the_type_doesnt_have_is_no_loss() =>
         IStoredJson.SkippingUnknownMembersAt(ThisAssemblyAt(8), TypeMap, isNoneType: _ => false)
                    .DescribeLosses(typeof(ReceiptHolder), StoredWithAMemberTheTypeDoesntHave, _rewritten).Must().BeEmpty();

      [XF] public void compared_as_read_by_a_reader_that_refuses_it_the_member_is_lost() =>
         StoredAt(8).DescribeLosses(typeof(ReceiptHolder), StoredWithAMemberTheTypeDoesntHave, _rewritten)
                    .Must().SequenceEqual(["Receipt.Unheard: stored 1, read back nothing"]);
   }

   public class listing_the_members_it_holds : When_comparing_a_value_stored_at_an_earlier_version_with_its_rewrite
   {
      readonly StoredMember _renamed = StoredAt(8).GetStoredMembers(typeof(ReceiptHolder), ReceiptStoredAt8).Single(it => it.Type == typeof(When_a_member_was_renamed_twice.Receipt));

      [XF] public void a_renamed_member_has_its_current_name() => _renamed.Name.Must().Be("Accepted");
      [XF] public void a_renamed_member_is_at_the_path_of_its_stored_names() => _renamed.Path.Must().Be("Receipt.Kept");
      [XF] public void a_renamed_members_full_name_includes_its_type_and_current_name() =>
         _renamed.FullName.Must().Be($"{typeof(When_a_member_was_renamed_twice.Receipt).FullName}.Accepted");

      [XF] public void a_renamed_member_with_a_stored_value_has_a_value() => _renamed.HasValue.Must().BeTrue();

      [XF] public void a_member_stored_as_null_has_no_value() =>
         StoredAt(8).GetStoredMembers(typeof(ReceiptHolder), """{ "Holder": null }""").Single().HasValue.Must().BeFalse();
   }
}

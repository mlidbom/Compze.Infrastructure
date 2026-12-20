using Compze.SerializedData;
using JetBrains.Annotations;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>Declarations that no migration could follow, which every serializer refuses as it first builds the type's contract, with a message<br/>
/// that says what to correct: the serializers <see cref="ICompzeSerializer.For"/> and <see cref="ICompzeSerializer.SkippingUnknownMembers"/><br/>
/// give, which never apply a declaration, as well as those that read at earlier versions.</summary>
public class When_a_declaration_is_invalid : SerializerAtVersionsTest
{
   static string WhyEachSerializerRefuses<TValue>(TValue value) where TValue : notnull
   {
      var refusals = new[]
                     {
                        ICompzeSerializer.For(TypeMap),
                        ICompzeSerializer.SkippingUnknownMembers(TypeMap),
                        AtVersion(TheBuildsVersion),
                        SkippingUnknownMembersAtVersion(0)
                     }.Select(serializer => Invoking(() => serializer.Serialize(value)).Must().Throw<InvalidOperationException>().Which.Message)
                      .Distinct()
                      .ToList();
      refusals.Must().HaveCount(1);
      return refusals[0];
   }

   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class OfVersion0
   {
      [RenamedFrom("Old", version: 0)] public int Current { get; set; }
   }

   [XF] public void a_declaration_of_a_version_below_1_is_refused() =>
      WhyEachSerializerRefuses(new OfVersion0()).Must().Contain("""[RenamedFrom("Old", version: 0)]""").Contain("1 or above");

   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class AboveTheAssemblysVersion
   {
      [RenamedFrom("Old", version: TheBuildsVersion + 1)] public int Current { get; set; }
   }

   [XF] public void a_declaration_of_a_version_above_the_one_its_assembly_declares_is_refused() =>
      WhyEachSerializerRefuses(new AboveTheAssemblysVersion()).Must().Contain($"version {TheBuildsVersion + 1}").Contain($"[assembly: SerializedDataVersion({TheBuildsVersion + 1})]");

   [RemovedMember("Discount", version: TheBuildsVersion + 1)]
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class RemovedAboveTheAssemblysVersion
   {
      public int Total { get; set; }
   }

   [XF] public void a_removal_of_a_version_above_the_one_its_assembly_declares_is_refused() =>
      WhyEachSerializerRefuses(new RemovedAboveTheAssemblysVersion()).Must().Contain("""[RemovedMember("Discount", version: 17)]""");

   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class RenamedTwiceInOneVersion
   {
      [RenamedFrom("First", version: 5)] [RenamedFrom("Second", version: 5)] public int Current { get; set; }
   }

   [XF] public void two_renames_of_one_member_in_one_version_are_refused() =>
      WhyEachSerializerRefuses(new RenamedTwiceInOneVersion()).Must().Contain("renamed more than once in version 5");

   ///<summary><c>Net</c> was <c>Total</c> before version 5, and the type has a <c>Total</c> too.</summary>
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class TwoMembersOfOneNameBeforeVersion5
   {
      [RenamedFrom("Total", version: 5)] public int Net { get; set; }
      public int Total { get; set; }
   }

   [XF] public void declarations_that_give_two_members_one_name_at_a_supported_version_are_refused_saying_at_which() =>
      WhyEachSerializerRefuses(new TwoMembersOfOneNameBeforeVersion5()).Must().Contain("At version 4 of").Contain("Net and Total").Contain("MinimumSupportedVersion = 5");

   ///<summary><c>Discount</c> was removed in version 14, and a new <c>Discount</c> added in 16: what was stored as <c>Discount</c> before 14 would<br/>
   /// be read into the new one.</summary>
   [RemovedMember("Discount", version: 14)]
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class RemovedIn14AndAddedAgainIn16
   {
      public int Total { get; set; }
      public int Discount { get; set; }
   }

   [XF] public void a_member_named_as_one_removed_in_a_later_supported_version_is_refused_saying_at_which() =>
      WhyEachSerializerRefuses(new RemovedIn14AndAddedAgainIn16()).Must().Contain("At version 13 of").Contain("Discount").Contain("MinimumSupportedVersion = 14");
}

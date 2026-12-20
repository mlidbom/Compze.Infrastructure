using Compze.SerializedData;
using JetBrains.Annotations;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>A member renamed from <c>Kept</c> in version 9 and from <c>Approved</c> in version 14: it is <c>Kept</c> at the versions below 9,<br/>
/// <c>Approved</c> at 9 to 13, and <c>Accepted</c>, its current name, from 14 on.</summary>
public class When_a_member_was_renamed_twice : SerializerAtVersionsTest
{
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class Receipt
   {
      [RenamedFrom("Kept", version: 9)] [RenamedFrom("Approved", version: 14)] public bool Accepted { get; set; }
   }

   static string StoredAs(string name) => $$"""{ "{{name}}": true }""";

   public class at_version_8 : When_a_member_was_renamed_twice
   {
      readonly ICompzeSerializer _serializer = AtVersion(8);

      [XF] public void it_is_read_as_Kept() => _serializer.Deserialize<Receipt>(StoredAs("Kept")).Accepted.Must().BeTrue();
      [XF] public void it_is_written_as_Kept() => _serializer.Serialize(new Receipt { Accepted = true }).Must().Contain("\"Kept\": true");
      [XF] public void Approved_is_refused() => Invoking(() => _serializer.Deserialize<Receipt>(StoredAs("Approved"))).Must().Throw<Exception>();
      [XF] public void Accepted_is_refused() => Invoking(() => _serializer.Deserialize<Receipt>(StoredAs("Accepted"))).Must().Throw<Exception>();
   }

   public class at_version_9 : When_a_member_was_renamed_twice
   {
      readonly ICompzeSerializer _serializer = AtVersion(9);

      [XF] public void it_is_read_as_Approved() => _serializer.Deserialize<Receipt>(StoredAs("Approved")).Accepted.Must().BeTrue();
      [XF] public void it_is_written_as_Approved() => _serializer.Serialize(new Receipt { Accepted = true }).Must().Contain("\"Approved\": true");
      [XF] public void Kept_is_refused() => Invoking(() => _serializer.Deserialize<Receipt>(StoredAs("Kept"))).Must().Throw<Exception>();
   }

   public class at_version_13 : When_a_member_was_renamed_twice
   {
      [XF] public void it_is_read_as_Approved() => AtVersion(13).Deserialize<Receipt>(StoredAs("Approved")).Accepted.Must().BeTrue();
   }

   public class at_version_14 : When_a_member_was_renamed_twice
   {
      readonly ICompzeSerializer _serializer = AtVersion(14);

      [XF] public void it_is_read_as_Accepted() => _serializer.Deserialize<Receipt>(StoredAs("Accepted")).Accepted.Must().BeTrue();
      [XF] public void it_is_written_as_Accepted() => _serializer.Serialize(new Receipt { Accepted = true }).Must().Contain("\"Accepted\": true");
      [XF] public void Approved_is_refused() => Invoking(() => _serializer.Deserialize<Receipt>(StoredAs("Approved"))).Must().Throw<Exception>();
   }

   public class by_the_serializer_For_gives : When_a_member_was_renamed_twice
   {
      [XF] public void it_is_read_as_Accepted() => Serializer.Deserialize<Receipt>(StoredAs("Accepted")).Accepted.Must().BeTrue();
      [XF] public void it_is_written_as_Accepted() => Serializer.Serialize(new Receipt { Accepted = true }).Must().Contain("\"Accepted\": true");
      [XF] public void Kept_is_refused() => Invoking(() => Serializer.Deserialize<Receipt>(StoredAs("Kept"))).Must().Throw<Exception>();
      [XF] public void Approved_is_refused() => Invoking(() => Serializer.Deserialize<Receipt>(StoredAs("Approved"))).Must().Throw<Exception>();
   }
}

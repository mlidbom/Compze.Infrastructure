using System.Text.Json.Serialization;
using Compze.SerializedData;
using JetBrains.Annotations;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>A member that System.Text.Json's <c>[JsonPropertyName]</c> names <c>emailAddress</c>, renamed from <c>mail</c> in version 5:<br/>
/// <c>[JsonPropertyName]</c> gives its current name.</summary>
public class When_a_member_named_with_JsonPropertyName_was_renamed : SerializerAtVersionsTest
{
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public class Contact
   {
      [JsonPropertyName("emailAddress")] [RenamedFrom("mail", version: 5)] public string Address { get; set; } = "";
   }

   [XF] public void at_version_4_it_is_read_as_its_previous_name() =>
      AtVersion(4).Deserialize<Contact>("""{ "mail": "ada@example.org" }""").Address.Must().Be("ada@example.org");

   [XF] public void at_version_5_it_is_read_as_the_name_JsonPropertyName_gives() =>
      AtVersion(5).Deserialize<Contact>("""{ "emailAddress": "ada@example.org" }""").Address.Must().Be("ada@example.org");

   [XF] public void the_serializer_For_gives_writes_it_as_the_name_JsonPropertyName_gives() =>
      Serializer.Serialize(new Contact { Address = "ada@example.org" }).Must().Contain("\"emailAddress\"");
}

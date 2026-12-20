using Compze.SerializedData;
using JetBrains.Annotations;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>A property of an interface renamed from <c>Mail</c> in version 3, declared on the interface alone: it applies to that property in<br/>
/// every class that implements the interface.</summary>
public class When_an_interfaces_property_was_renamed : SerializerAtVersionsTest
{
   [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] public interface IRegistered
   {
      [RenamedFrom("Mail", version: 3)] string Email { get; }
   }

   public sealed class Registered : IRegistered
   {
      public Registered(string email) => Email = email;
      public string Email { get; }
   }

   public sealed record RegisteredAsARecord(string Email) : IRegistered;

   const string StoredAsMail = """{ "Mail": "ada@example.org" }""";
   const string StoredAsEmail = """{ "Email": "ada@example.org" }""";

   public class at_version_2 : When_an_interfaces_property_was_renamed
   {
      readonly ICompzeSerializer _serializer = AtVersion(2);

      [XF] public void a_class_that_implements_it_reads_it_as_Mail() => _serializer.Deserialize<Registered>(StoredAsMail).Email.Must().Be("ada@example.org");
      [XF] public void a_record_that_implements_it_reads_it_as_Mail() => _serializer.Deserialize<RegisteredAsARecord>(StoredAsMail).Email.Must().Be("ada@example.org");
      [XF] public void a_class_that_implements_it_writes_it_as_Mail() => _serializer.Serialize(new Registered("ada@example.org")).Must().Contain("\"Mail\"");
   }

   public class at_version_3 : When_an_interfaces_property_was_renamed
   {
      [XF] public void a_class_that_implements_it_reads_it_as_Email() => AtVersion(3).Deserialize<Registered>(StoredAsEmail).Email.Must().Be("ada@example.org");
   }

   public class by_the_serializer_For_gives : When_an_interfaces_property_was_renamed
   {
      [XF] public void a_class_that_implements_it_reads_it_as_Email() => Serializer.Deserialize<Registered>(StoredAsEmail).Email.Must().Be("ada@example.org");
      [XF] public void Mail_is_refused() => Invoking(() => Serializer.Deserialize<Registered>(StoredAsMail)).Must().Throw<Exception>();
   }
}

using System.Reflection;
using Compze.SerializedData;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>An interface's property renamed from <c>Mail</c> in version 3 of the interface's assembly, <c>Orders.Tapi</c>, and implemented by<br/>
/// classes of another assembly, <c>Orders.Domain</c>, at version 7: the rename versions with the assembly that declares it.</summary>
public class When_an_interface_in_another_assembly_had_its_property_renamed : SerializerTest
{
   static readonly Assembly Domain = CompiledAfterTheInterfacesAssembly();

   const string TheInterfacesAssembly = """
      using Compze.SerializedData;

      [assembly: SerializedDataVersion(3)]

      namespace Orders;

      public interface IRegistered
      {
         [RenamedFrom("Mail", version: 3)] string Email { get; }
      }
      """;

   const string TheClassesAssembly = """
      using Compze.SerializedData;

      [assembly: SerializedDataVersion(7)]

      namespace Orders;

      public class Registered : IRegistered
      {
         public string Email { get; set; } = "";
      }

      ///<summary>Contact was Email before version 5 of Orders.Domain, and Email is Mail before version 3 of Orders.Tapi: at Orders.Tapi 3
      /// and Orders.Domain 4, both are Email.</summary>
      public class Profile : IRegistered
      {
         public string Email { get; set; } = "";
         [RenamedFrom("Email", version: 5)] public string Contact { get; set; } = "";
      }
      """;

   static Assembly CompiledAfterTheInterfacesAssembly()
   {
      var compiled = new AssembliesCompiledFromSource();
      compiled.Compile("Orders.Tapi", TheInterfacesAssembly);
      return compiled.Compile("Orders.Domain", TheClassesAssembly);
   }

   static readonly Type Registered = Domain.GetType("Orders.Registered")!;

   static ICompzeSerializer At(int tapiVersion, int domainVersion) =>
      ICompzeSerializer.At(SerializedDataVersions.From([KeyValuePair.Create("Orders.Tapi", tapiVersion), KeyValuePair.Create("Orders.Domain", domainVersion)]), TypeMap);

   [XF] public void at_version_2_of_the_interfaces_assembly_it_is_read_as_Mail() =>
      Serializer.Serialize(At(tapiVersion: 2, domainVersion: 7).Deserialize(Registered, """{ "Mail": "ada@example.org" }""")!)
                .Must().Contain("\"Email\": \"ada@example.org\"");

   [XF] public void at_version_3_of_the_interfaces_assembly_it_is_read_as_Email_whatever_the_version_of_the_classs() =>
      Serializer.Serialize(At(tapiVersion: 3, domainVersion: 0).Deserialize(Registered, """{ "Email": "ada@example.org" }""")!)
                .Must().Contain("\"Email\": \"ada@example.org\"");

   [XF] public void declarations_that_give_two_members_one_name_at_a_combination_of_the_assemblies_versions_are_refused_saying_at_which() =>
      Invoking(() => Serializer.Serialize(Activator.CreateInstance(Domain.GetType("Orders.Profile")!)!)).Must().Throw<InvalidOperationException>()
                                                                                                         .Which.Message.Must().Contain("At version 4 of Orders.Domain's serialized data and version 3 of Orders.Tapi's");
}

using System.Reflection;
using Compze.SerializedData;
using Compze.TypeIdentifiers;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>An interface's property renamed from <c>Mail</c> in version 3 of the interface's assembly, <c>Orders.Tapi</c>, and implemented by<br/>
/// classes of another assembly, <c>Orders.Domain</c>, at version 7: the rename versions with the assembly that declares it.</summary>
public class When_an_interface_in_another_assembly_had_its_property_renamed
{
   static readonly AssembliesCompiledFromSource Compiled = new();
   static readonly Assembly Tapi = Compiled.Compile("Orders.Tapi", TheInterfacesAssembly);
   static readonly Assembly Domain = Compiled.Compile("Orders.Domain", TheClassesAssembly);

   static readonly ITypeMap TypeMap = new TypeMapBuilder().MapTypesFromAssembly(Tapi).MapTypesFromAssembly(Domain).Build();

   static readonly ICompzeSerializer Serializer = ICompzeSerializer.For(TypeMap);

   const string TheInterfacesAssembly = """
      using Compze.SerializedData;
      using Compze.TypeIdentifiers;

      [assembly: SerializedDataVersion(3)]
      [assembly: AssemblyTypeMapper(typeof(Orders.TapiTypeMapper))]

      namespace Orders;

      public interface IRegistered
      {
         [RenamedFrom("Mail", version: 3)] string Email { get; }
      }

      class TapiTypeMapper : IAssemblyTypeMapper
      {
         public void Map(IAssemblyTypeMappingRegistrar map) => map.Map<IRegistered>("5b8e2c71-3d4f-4a96-b0e2-7c1d9f3a8e44");
      }
      """;

   const string TheClassesAssembly = """
      using Compze.SerializedData;
      using Compze.TypeIdentifiers;

      [assembly: SerializedDataVersion(7)]
      [assembly: AssemblyTypeMapper(typeof(Orders.DomainTypeMapper))]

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

      class DomainTypeMapper : IAssemblyTypeMapper
      {
         public void Map(IAssemblyTypeMappingRegistrar map) => map.Map<Registered>("9a4c6e13-8b2d-4f75-a3c0-2e6b1d8f5c33");
      }
      """;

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

   [XF] public void with_a_type_map_that_has_no_type_of_the_interfaces_assembly_a_class_that_implements_it_is_refused_saying_so() =>
      Invoking(() => ICompzeSerializer.For(new TypeMapBuilder().MapTypesFromAssembly(Domain).Build()).Serialize(Activator.CreateInstance(Registered)!))
        .Must().Throw<InvalidOperationException>().Which.Message.Must().Contain("the type map has no type of Orders.Tapi");
}

using System.Reflection;
using Compze.SerializedData;
using Compze.TypeIdentifiers;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>The values in <c>Orders.Values</c> are stored as members of other types and need no type ids of their own.<br/>
/// The assembly still declares a rename in version 2, so the database must know its version.</summary>
public class When_an_assembly_declares_changes_but_maps_no_types
{
   static readonly Assembly Values = new AssembliesCompiledFromSource().Compile("Orders.Values", """
      using Compze.SerializedData;
      using Compze.TypeIdentifiers;

      [assembly: SerializedDataVersion(2)]
      [assembly: AssemblyTypeMapper(typeof(Orders.TypeMapper))]

      namespace Orders;

      public class Money
      {
         [RenamedFrom("Amt", version: 2)] public decimal Amount { get; set; }
      }

      class TypeMapper : IAssemblyTypeMapper
      {
         public void Map(IAssemblyTypeMappingRegistrar map) {}
      }
      """);

   static readonly ITypeMap WithTheAssembly = new TypeMapBuilder().MapTypesFromAssembly(Values).Build();

   static object Money() => Activator.CreateInstance(Values.GetType("Orders.Money")!)!;

   [XF] public void without_the_assembly_in_the_type_map_the_serializer_says_to_include_it() =>
      Invoking(() => ICompzeSerializer.For(new TypeMapBuilder().Build()).Serialize(Money())).Must().Throw<InvalidOperationException>()
                                                                                            .Which.Message.Must().Contain("the type map does not include Orders.Values")
                                                                                            .Contain("MapTypesFromAssembly");

   [XF] public void with_the_assembly_in_the_type_map_the_serializer_writes_the_current_member() =>
      ICompzeSerializer.For(WithTheAssembly).Serialize(Money()).Must().Contain("\"Amount\": 0");

   [XF] public void with_the_assembly_in_the_type_map_the_serializer_honours_the_rename_at_earlier_versions() =>
      ICompzeSerializer.At(SerializedDataVersions.Zero, WithTheAssembly).Serialize(Money()).Must().Contain("\"Amt\": 0");
}

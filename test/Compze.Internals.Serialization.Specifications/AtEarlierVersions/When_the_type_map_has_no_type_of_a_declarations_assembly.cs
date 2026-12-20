using System.Reflection;
using Compze.TypeIdentifiers;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>A value type of an assembly of its own, <c>Orders.Values</c>, with a member renamed in version 2, stored only as a member of<br/>
/// other types: a domain database records the version of each assembly its type map has types of, so for this one to be recorded, the type<br/>
/// map must have a type of it.</summary>
public class When_the_type_map_has_no_type_of_a_declarations_assembly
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
         public void Map(IAssemblyTypeMappingRegistrar map) => map.Map<Money>("2c7e9a41-6f3b-4d58-b1a2-8e0c5d4f9b55");
      }
      """);

   static object Money() => Activator.CreateInstance(Values.GetType("Orders.Money")!)!;

   [XF] public void a_type_with_changes_declared_in_it_is_refused_saying_to_map_a_type_of_it() =>
      Invoking(() => ICompzeSerializer.For(new TypeMapBuilder().Build()).Serialize(Money())).Must().Throw<InvalidOperationException>()
                                                                                            .Which.Message.Must().Contain("the type map has no type of Orders.Values")
                                                                                            .Contain("Map a type of Orders.Values");

   [XF] public void once_the_type_map_has_a_type_of_it_the_type_is_serialized() =>
      ICompzeSerializer.For(new TypeMapBuilder().MapTypesFromAssembly(Values).Build()).Serialize(Money()).Must().Contain("\"Amount\": 0");
}

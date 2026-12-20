using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>A rename declared in an assembly that declares no serialized data version: its version can be of no version of the assembly's.</summary>
public class When_a_declarations_assembly_declares_no_version : SerializerTest
{
   static readonly Type Receipt = new AssembliesCompiledFromSource().Compile("Orders.Unversioned", """
      using Compze.SerializedData;

      namespace Orders;

      public class Receipt
      {
         [RenamedFrom("Kept", version: 1)] public bool Accepted { get; set; }
      }
      """).GetType("Orders.Receipt")!;

   [XF] public void the_serializer_For_gives_refuses_it_saying_to_declare_the_assemblys_version() =>
      Invoking(() => Serializer.Serialize(Activator.CreateInstance(Receipt)!)).Must().Throw<InvalidOperationException>()
                                                                               .Which.Message.Must().Contain("Orders.Unversioned, declares no serialized data version")
                                                                               .Contain("[assembly: SerializedDataVersion(1)]");
}

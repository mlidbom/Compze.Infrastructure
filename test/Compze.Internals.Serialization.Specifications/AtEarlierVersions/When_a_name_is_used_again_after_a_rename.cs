using System.Reflection;
using Compze.SerializedData;
using Compze.TypeIdentifiers;
using static Compze.Must.MustActions;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary><c>X</c> renamed to <c>Y</c> in version 14, and a new member <c>X</c> added in version 15: before 14 both would be <c>X</c>. That is<br/>
/// refused until the assembly's minimum supported version is 14, when no data stored before 14 is read any longer.</summary>
public class When_a_name_is_used_again_after_a_rename
{
   ///<summary>The types, in an assembly whose type mapper maps <c>Entry</c> to <paramref name="guid"/>.</summary>
   static string TheTypesMappingEntryTo(string guid) => $$"""
      [assembly: Compze.TypeIdentifiers.AssemblyTypeMapper(typeof(Orders.TypeMapper))]

      namespace Orders;

      public class Entry
      {
         [Compze.SerializedData.RenamedFrom("X", version: 14)] public int Y { get; set; }
         public int X { get; set; }
      }

      class TypeMapper : Compze.TypeIdentifiers.IAssemblyTypeMapper
      {
         public void Map(Compze.TypeIdentifiers.IAssemblyTypeMappingRegistrar map) => map.Map<Entry>("{{guid}}");
      }
      """;

   static readonly AssembliesCompiledFromSource Compiled = new();

   static readonly Assembly Ledger =
      Compiled.Compile("Orders.Ledger", "[assembly: Compze.SerializedData.SerializedDataVersion(15, MinimumSupportedVersion = 14)]\n"
                                      + TheTypesMappingEntryTo("6f0b1a32-5a7e-4c2d-9a51-0b8e3d7c4f11"));

   static readonly Assembly OlderLedger =
      Compiled.Compile("Orders.OlderLedger", "[assembly: Compze.SerializedData.SerializedDataVersion(15)]\n" + TheTypesMappingEntryTo("0d3f8e5b-27c4-4b6a-8e1f-5c2a9b7d6e22"));

   static readonly ITypeMap TypeMap = new TypeMapBuilder().MapTypesFromAssembly(Ledger).MapTypesFromAssembly(OlderLedger).Build();

   static readonly ICompzeSerializer Serializer = ICompzeSerializer.For(TypeMap);

   static readonly Type EntryOnceMinimumSupportedVersionIs14 = Ledger.GetType("Orders.Entry")!;

   static readonly Type EntryWithNoMinimumSupportedVersion = OlderLedger.GetType("Orders.Entry")!;

   static ICompzeSerializer LedgerAt(int version) =>
      ICompzeSerializer.At(SerializedDataVersions.From([KeyValuePair.Create("Orders.Ledger", version)]), TypeMap);

   [XF] public void once_the_minimum_supported_version_is_14_the_serializer_For_gives_accepts_it() =>
      Serializer.Serialize(Activator.CreateInstance(EntryOnceMinimumSupportedVersionIs14)!).Must().Contain("\"X\": 0");

   [XF] public void once_the_minimum_supported_version_is_14_what_was_stored_at_14_is_read() =>
      Serializer.Serialize(LedgerAt(14).Deserialize(EntryOnceMinimumSupportedVersionIs14, """{ "Y": 1, "X": 2 }""")!).Must().Contain("\"Y\": 1").Contain("\"X\": 2");

   [XF] public void once_the_minimum_supported_version_is_14_reading_at_13_is_refused() =>
      Invoking(() => LedgerAt(13).Deserialize(EntryOnceMinimumSupportedVersionIs14, """{ "X": 1 }""")).Must().Throw<InvalidOperationException>()
                                                                                                         .Which.Message.Must().Contain("At version 13 of Orders.Ledger");

   [XF] public void with_no_minimum_supported_version_the_serializer_For_gives_refuses_it() =>
      Invoking(() => Serializer.Serialize(Activator.CreateInstance(EntryWithNoMinimumSupportedVersion)!)).Must().Throw<InvalidOperationException>()
                                                                                                          .Which.Message.Must().Contain("At version 13 of Orders.OlderLedger")
                                                                                                          .Contain("MinimumSupportedVersion = 14");
}

using Compze.SerializedData;

[assembly: SerializedDataVersion(16)]

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>The base of the specifications of serializing at versions of this assembly's serialized data, which it declares to be 16.</summary>
public class SerializerAtVersionsTest : SerializerTest
{
   ///<summary>The version this assembly declares.</summary>
   internal const int TheBuildsVersion = 16;

   ///<summary>This assembly at <paramref name="version"/>.</summary>
   internal static SerializedDataVersions ThisAssemblyAt(int version) =>
      SerializedDataVersions.From([KeyValuePair.Create(typeof(SerializerAtVersionsTest).Assembly.GetName().Name!, version)]);

   ///<summary>A serializer of this assembly's types at <paramref name="version"/> of its serialized data.</summary>
   internal static ICompzeSerializer AtVersion(int version) => ICompzeSerializer.At(ThisAssemblyAt(version), TypeMap);

   ///<summary>A serializer of this assembly's types at <paramref name="version"/> of its serialized data that skips unknown members.</summary>
   internal static ICompzeSerializer SkippingUnknownMembersAtVersion(int version) => ICompzeSerializer.SkippingUnknownMembersAt(ThisAssemblyAt(version), TypeMap);
}

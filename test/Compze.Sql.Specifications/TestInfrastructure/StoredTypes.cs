using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.TypeIdentifiers;

[assembly: SerializedDataVersion(1)]
[assembly: AssemblyTypeMapper(typeof(StoredTypesMapper))]

namespace Compze.Sql.Specifications.TestInfrastructure;

///<summary>The types whose values the specifications store, of this assembly, which declares version 1 of its serialized data.</summary>
static class StoredTypes
{
   ///<summary>The version this assembly declares of its serialized data.</summary>
   internal const int TheBuildsVersion = 1;

   ///<summary>This assembly's name, as a domain database records its version.</summary>
   internal static string AssemblyName => typeof(StoredTypes).Assembly.GetName().Name!;

   ///<summary>The versions at which this assembly is at <paramref name="version"/>, and every other assembly at 0.</summary>
   internal static SerializedDataVersions ThisAssemblyAt(int version) => SerializedDataVersions.From([KeyValuePair.Create(AssemblyName, version)]);
}

///<summary>A receipt for a message, after three of its members were renamed in version 1 of this assembly's serialized data: data stored at<br/>
/// version 0 has them as <c>Offer</c>, <c>Kept</c> and <c>WhyRefused</c>.</summary>
public sealed class Receipt : IEquatable<Receipt>
{
   public Receipt(Guid messageId, bool accepted, string? refusalReason)
   {
      MessageId = messageId;
      Accepted = accepted;
      RefusalReason = refusalReason;
   }

   [RenamedFrom("Offer", version: 1)] public Guid MessageId { get; }
   [RenamedFrom("Kept", version: 1)] public bool Accepted { get; }
   [RenamedFrom("WhyRefused", version: 1)] public string? RefusalReason { get; }

   public bool Equals(Receipt? other) => other is not null && MessageId == other.MessageId && Accepted == other.Accepted && RefusalReason == other.RefusalReason;
   public override bool Equals(object? obj) => Equals(obj as Receipt);
   public override int GetHashCode() => HashCode.Combine(MessageId, Accepted, RefusalReason);
}

///<summary>A value that loses data on a round trip: it keeps the first three characters of the text it is created with.</summary>
public sealed class Abbreviation
{
   public Abbreviation(string text) => Text = text.Length > 3 ? text[..3] : text;

   public string Text { get; }
}

#pragma warning disable CA1812 // Instantiated through the [assembly: AssemblyTypeMapper(typeof(...))] attribute.
sealed class StoredTypesMapper : IAssemblyTypeMapper
#pragma warning restore CA1812
{
   public void Map(IAssemblyTypeMappingRegistrar registrar) =>
      registrar.Map<Receipt>("0d4b8f6c-1f0e-4a6e-9a63-5d1c2b7e9f41")
               .Map<Abbreviation>("6a2e3c94-7b51-4e0d-8f2a-c3b9d1e04a77");
}

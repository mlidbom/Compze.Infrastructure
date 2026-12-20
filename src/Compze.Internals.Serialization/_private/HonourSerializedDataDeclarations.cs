using System.Text.Json.Serialization.Metadata;
using Compze.SerializedData;

namespace Compze.Internals.Serialization._private;

///<summary>Reads and writes a type as it was serialized at the versions a serializer reads at: a member that<br/>
/// <see cref="RenamedFromAttribute"/> declares renamed in a later version as the name it had then, and a stored member that<br/>
/// <see cref="RemovedMemberAttribute"/> declares removed in a later version skipped. At the versions the build declares, no valid<br/>
/// declaration is of a later version, so none applies.</summary>
///<remarks>At every version, it refuses an invalid declaration as it builds the type's contract, with a message that says what to correct:<br/>
/// one whose version is below 1, or above the version its assembly declares, one in an assembly that declares no version, and<br/>
/// declarations that would give two members one name at a version the assemblies support.</remarks>
sealed class HonourSerializedDataDeclarations
{
   readonly SerializedDataVersions? _readAt;

   HonourSerializedDataDeclarations(SerializedDataVersions? readAt) => _readAt = readAt;

   ///<summary>At the versions the build declares: refuses invalid declarations, and applies none.</summary>
   internal static HonourSerializedDataDeclarations AtTheBuildsVersions { get; } = new(readAt: null);

   ///<summary>At <paramref name="versions"/>.</summary>
   internal static HonourSerializedDataDeclarations At(SerializedDataVersions versions) => new(versions);

   internal void Modify(JsonTypeInfo typeInfo)
   {
      if(typeInfo.Kind != JsonTypeInfoKind.Object || DeclaredChangesOfAType.Of(typeInfo) is not {} changes) return;

      changes.RefuseAmbiguousNamesAtEachSupportedVersion();
      if(_readAt is null) return;

      changes.RefuseAmbiguousNamesAt(_readAt);
      changes.ApplyAt(typeInfo, _readAt);
   }
}

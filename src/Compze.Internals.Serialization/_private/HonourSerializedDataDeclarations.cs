using System.Reflection;
using System.Text.Json.Serialization.Metadata;
using Compze.SerializedData;
using Compze.TypeIdentifiers;

namespace Compze.Internals.Serialization._private;

///<summary>Reads and writes a type as it was serialized at the versions a serializer reads at: a member that<br/>
/// <see cref="RenamedFromAttribute"/> declares renamed in a later version as the name it had then, and a stored member that<br/>
/// <see cref="RemovedMemberAttribute"/> declares removed in a later version skipped. At the versions the build declares, no valid<br/>
/// declaration is of a later version, so none applies.</summary>
///<remarks>At every version, it refuses an invalid declaration as it builds the type's contract, with a message that says what to correct:<br/>
/// one whose version is below 1, or above the version its assembly declares, one in an assembly that declares no version, one in an<br/>
/// assembly outside <see cref="ITypeMap.Assemblies"/>, and declarations that would give two members one name at a supported version.</remarks>
sealed class HonourSerializedDataDeclarations
{
   readonly IReadOnlySet<Assembly> _assembliesOfTheTypeMap;
   readonly SerializedDataVersions? _readAt;

   ///<param name="assembliesOfTheTypeMap">The assemblies the type map was built from, <see cref="ITypeMap.Assemblies"/>.</param>
   ///<param name="readAt">The versions to read and write at, or null for the versions the build declares, at which it applies no declaration.</param>
   internal HonourSerializedDataDeclarations(IReadOnlySet<Assembly> assembliesOfTheTypeMap, SerializedDataVersions? readAt)
   {
      _assembliesOfTheTypeMap = assembliesOfTheTypeMap;
      _readAt = readAt;
   }

   internal void Modify(JsonTypeInfo typeInfo)
   {
      if(typeInfo.Kind != JsonTypeInfoKind.Object || DeclaredChangesOfAType.Of(typeInfo) is not {} changes) return;

      changes.RefuseAssembliesOutsideTheTypeMap(_assembliesOfTheTypeMap);
      changes.RefuseAmbiguousNamesAtEachSupportedVersion();
      if(_readAt is not null) changes.ApplyAt(_readAt);
   }
}

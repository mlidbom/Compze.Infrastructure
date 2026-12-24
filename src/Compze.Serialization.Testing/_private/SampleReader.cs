using Compze.Internals.Serialization;
using Compze.Internals.Serialization._internal;
using Compze.SerializedData;
using Compze.TypeIdentifiers;

namespace Compze.Serialization.Testing._private;

///<summary>Reads the samples stored at one set of serialized data versions, as a migration of a domain database reads what was stored at them.</summary>
sealed class SampleReader(SerializedDataVersions versions, ITypeMap typeMap, ICompzeSerializer currentSerializer)
{
   readonly ICompzeSerializer _serializerAtVersions = ICompzeSerializer.At(versions, typeMap);
   readonly IStoredJson _storedJson = IStoredJson.At(versions, typeMap);
   readonly StoredJsonMembers _members = StoredJsonMembers.At(versions, typeMap);
   readonly ICompzeSerializer _currentSerializer = currentSerializer;

   ///<summary>Reads <paramref name="json"/>, stored as a <paramref name="storedType"/>, writes what it read again as the build writes it, and describes<br/>
   /// what that lost of <paramref name="json"/>: a line for each member lost. Throws as the serializer does where it can't read it.</summary>
   internal IReadOnlyList<string> DescribeLosses(Type storedType, string json) =>
      _storedJson.DescribeLosses(storedType, stored: json, rewritten: _currentSerializer.Serialize(_serializerAtVersions.Deserialize(storedType, json)!, storedType));

   ///<summary>Each member that <paramref name="json"/>, stored as a <paramref name="storedType"/>, holds: one renamed since, by its current name.</summary>
   internal IReadOnlyList<StoredMember> GetStoredMembers(Type storedType, string json) => _members.GetStoredMembers(storedType, json);
}

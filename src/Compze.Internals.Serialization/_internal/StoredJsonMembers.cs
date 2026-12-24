using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Compze.Abstractions;
using Compze.Internals.Serialization._private;
using Compze.SerializedData;
using Compze.TypeIdentifiers;

namespace Compze.Internals.Serialization._internal;

///<summary>Each member stored JSON holds, of the type it is a member of, wherever that type sits: as a member, in a collection, or behind<br/>
/// an interface. A dictionary's keys are its data, not members. A member renamed since the JSON was stored is listed by its current name,<br/>
/// at the path of the stored names.</summary>
sealed class StoredJsonMembers
{
   readonly TypesInStoredJson _types;

   StoredJsonMembers(TypesInStoredJson types) => _types = types;

   ///<summary>The members of JSON of <paramref name="typeMap"/>'s types, stored at <paramref name="versions"/>.</summary>
   internal static StoredJsonMembers At(SerializedDataVersions versions, ITypeMap typeMap) => new(TypesInStoredJson.At(versions, typeMap));

   ///<summary>The members of <paramref name="json"/>, stored as a <paramref name="type"/>.</summary>
   internal IReadOnlyList<StoredMember> GetStoredMembers(Type type, string json)
   {
      var members = new List<StoredMember>();
      Collect(type, JsonNode.Parse(json), path: "", members);
      return members;
   }

   void Collect(Type declared, JsonNode? json, string path, List<StoredMember> members)
   {
      switch(json)
      {
         case JsonObject value:
            CollectMembers(_types.TypeOf(value, declared), value, path, members);
            break;
         case JsonArray items:
            var itemType = _types.ItemTypeOf(declared);
            foreach(var item in items) Collect(itemType, item, $"{path}[]", members);
            break;
      }
   }

   void CollectMembers(Type type, JsonObject value, string path, List<StoredMember> members)
   {
      var kind = _types.KindOf(type);
      foreach(var (member, memberValue) in value)
      {
         if(member == TypesInStoredJson.TypeIdPropertyName) continue;

         var memberType = _types.TypeOfMember(type, member);
         if(kind == JsonTypeInfoKind.Object) members.Add(new StoredMember(type, _types.DeclaringTypeOf(type, member), _types.CurrentNameOf(type, member), Within(path, member), HasValue(memberValue, memberType)));
         Collect(memberType, memberValue, PathOf(kind, path, member), members);
      }
   }

   ///<summary>Whether <paramref name="value"/>, where a <paramref name="declared"/> is declared, holds a value: not null, not an<br/>
   /// <see cref="Option{T}.None"/>, and not a collection with no items.</summary>
   bool HasValue(JsonNode? value, Type declared) =>
      value switch
      {
         null => false,
         JsonArray items => items.Count > 0,
         JsonObject members when members[TypesInStoredJson.ItemsPropertyName] is JsonArray items => items.Count > 0,
         JsonObject members when _types.TypeIdIn(members) is null && _types.KindOf(declared) == JsonTypeInfoKind.Dictionary => members.Count > 0,
         JsonObject members => !IsNone(members),
         _ => true
      };

   bool IsNone(JsonObject value) => _types.TypeIdIn(value) is { IsGenericType: true } type && type.GetGenericTypeDefinition() == typeof(Option<>.None);

   ///<summary>The path of what <paramref name="member"/> holds, in an object of a <paramref name="kind"/> at <paramref name="path"/>: a<br/>
   /// member's own path, a dictionary's values as its items, and the items a collection's <c>$type</c> is written beside as the collection.</summary>
   static string PathOf(JsonTypeInfoKind kind, string path, string member) =>
      kind switch
      {
         JsonTypeInfoKind.Object => Within(path, member),
         JsonTypeInfoKind.Dictionary => $"{path}[]",
         _ => path
      };

   static string Within(string path, string member) => path.Length == 0 ? member : $"{path}.{member}";
}

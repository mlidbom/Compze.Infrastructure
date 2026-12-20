using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace Compze.Internals.Serialization._private;

///<summary>What JSON written again, from what was read of stored JSON, has lost of it: each member the stored JSON holds with a value that<br/>
/// the rewritten JSON doesn't hold with an equal value, nested members and the items of arrays included. The stored JSON is at the<br/>
/// versions <see cref="TypesInStoredJson"/> reads it at, and the rewritten JSON at the versions the build declares.</summary>
///<remarks>No loss: member order and formatting; members stored as null; members only the rewritten JSON holds; a member renamed since the<br/>
/// JSON was stored, which the rewritten JSON holds under its current name; and members the reader skips on purpose: those the type of their<br/>
/// object declares removed, and, for a reader that skips them, those the type doesn't have. Items of arrays are compared in order, numbers<br/>
/// by their value, and the <c>$type</c>s by the types they resolve to, so that a retired type id and the id of the type it is read as are<br/>
/// the same.</remarks>
sealed class LossesOfAReadBack
{
   static readonly JsonSerializerOptions ReadableInMessages = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

   readonly TypesInStoredJson _types;

   internal LossesOfAReadBack(TypesInStoredJson types) => _types = types;

   ///<summary>A line for each member of <paramref name="stored"/>, JSON of a <paramref name="type"/>, that <paramref name="rewritten"/> lost.</summary>
   internal IReadOnlyList<string> DescribeLosses(Type type, string stored, string rewritten)
   {
      var losses = new List<string>();
      Compare(type, JsonNode.Parse(stored), JsonNode.Parse(rewritten), path: "", losses);
      return losses;
   }

   void Compare(Type declared, JsonNode? stored, JsonNode? rewritten, string path, List<string> losses)
   {
      switch(stored)
      {
         case null:
            return;
         case JsonObject storedObject:
            CompareObjects(declared, storedObject, rewritten, path, losses);
            return;
         case JsonArray storedArray:
            CompareArrays(_types.ItemTypeOf(declared), storedArray, rewritten, path, losses);
            return;
         default:
            if(!SameValue(stored.AsValue(), rewritten)) losses.Add(Lost(path, stored, rewritten));
            return;
      }
   }

   void CompareObjects(Type declared, JsonObject stored, JsonNode? rewritten, string path, List<string> losses)
   {
      if(rewritten is not JsonObject rewrittenObject)
      {
         losses.Add(Lost(path, stored, rewritten));
         return;
      }

      var type = _types.TypeOf(stored, declared);
      if(type != _types.TypeOf(rewrittenObject, declared))
         losses.Add($"{PathOf(path, TypesInStoredJson.TypeIdPropertyName)}: stored as a {type.FullName}, read back as a {_types.TypeOf(rewrittenObject, declared).FullName}");

      foreach(var (member, value) in stored)
      {
         if(value is null || member == TypesInStoredJson.TypeIdPropertyName || _types.SkipsStoredMember(type, member)) continue;

         var memberPath = PathOf(path, member);
         if(!rewrittenObject.TryGetPropertyValue(_types.CurrentNameOf(type, member), out var rewrittenValue)) losses.Add(Lost(memberPath, value, rewritten: null));
         else Compare(_types.TypeOfMember(type, member), value, rewrittenValue, memberPath, losses);
      }
   }

   void CompareArrays(Type itemType, JsonArray stored, JsonNode? rewritten, string path, List<string> losses)
   {
      if(rewritten is not JsonArray rewrittenArray || rewrittenArray.Count != stored.Count)
      {
         losses.Add(Lost(path, stored, rewritten));
         return;
      }

      for(var index = 0; index < stored.Count; index++)
         Compare(itemType, stored[index], rewrittenArray[index], $"{path}[{index}]", losses);
   }

   static bool SameValue(JsonValue stored, JsonNode? rewritten) =>
      rewritten is JsonValue rewrittenValue
   && stored.GetValueKind() == rewrittenValue.GetValueKind()
   && stored.GetValueKind() switch
      {
         JsonValueKind.Number => SameNumber(stored.ToJsonString(), rewrittenValue.ToJsonString()),
         JsonValueKind.String => stored.GetValue<string>() == rewrittenValue.GetValue<string>(),
         _ => stored.ToJsonString() == rewrittenValue.ToJsonString()
      };

   static bool SameNumber(string stored, string rewritten) =>
      decimal.TryParse(stored, NumberStyles.Float, CultureInfo.InvariantCulture, out var storedDecimal)
   && decimal.TryParse(rewritten, NumberStyles.Float, CultureInfo.InvariantCulture, out var rewrittenDecimal)
         ? storedDecimal == rewrittenDecimal
         : double.Parse(stored, CultureInfo.InvariantCulture).Equals(double.Parse(rewritten, CultureInfo.InvariantCulture));

   static string PathOf(string path, string member) => path.Length == 0 ? member : $"{path}.{member}";

   static string Lost(string path, JsonNode stored, JsonNode? rewritten) =>
      $"{(path.Length == 0 ? "the whole value" : path)}: stored {stored.ToJsonString(ReadableInMessages)}, read back {(rewritten is null ? "nothing" : rewritten.ToJsonString(ReadableInMessages))}";
}

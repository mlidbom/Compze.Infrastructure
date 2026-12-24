using System.Text.Json.Serialization.Metadata;
using Compze.Internals.Contracts;
using static Compze.Internals.Contracts.Contract;

namespace Compze.Internals.Serialization._private;

///<summary>Skips a stored member that the type names as removed with <see cref="RemovedMembersAttribute"/>, which Compze's options would<br/>
/// otherwise refuse as a member the type doesn't have.</summary>
///<remarks>Each removed member gets a property with neither getter nor setter, so System.Text.Json skips its value. Its private type
/// prevents it from binding a consumer's constructor parameter that happens to have the removed spelling.</remarks>
static class HonourRemovedMembers
{
   internal static void Modify(JsonTypeInfo typeInfo)
   {
      if(typeInfo.Kind != JsonTypeInfoKind.Object) return;

      foreach(var name in RemovedMembersAttribute.NamesRemovedFrom(typeInfo.Type))
      {
         State.Assert(!StillHasAMemberNamed(typeInfo, name), $"{typeInfo.Type.FullName} names {name} as a removed member, and still has a member of that name.");
         Skip(typeInfo, name);
      }
   }

   ///<summary>Skips a stored member of <paramref name="name"/> when reading the type of <paramref name="typeInfo"/>, unless it is skipped already.</summary>
   internal static void Skip(JsonTypeInfo typeInfo, string name)
   {
      if(SkipsAMemberNamed(typeInfo, name)) return;
      typeInfo.Properties.Add(typeInfo.CreateJsonPropertyInfo(typeof(RemovedMember), name));
   }

   ///<summary>Whether <paramref name="property"/> is one that skips a removed member.</summary>
   internal static bool Skips(JsonPropertyInfo property) => property.PropertyType == typeof(RemovedMember);

   static bool StillHasAMemberNamed(JsonTypeInfo typeInfo, string name) => typeInfo.Properties.Any(it => it.Name == name && !Skips(it));

   static bool SkipsAMemberNamed(JsonTypeInfo typeInfo, string name) => typeInfo.Properties.Any(it => it.Name == name && Skips(it));

   static class RemovedMember;
}

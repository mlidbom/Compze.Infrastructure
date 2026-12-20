using Compze.Internals.Serialization._private;
using Compze.SerializedData;
using Compze.TypeIdentifiers;

namespace Compze.Internals.Serialization;

///<summary>JSON that Compze's serializer wrote of a type map's types, read for what it holds: for checking that what an earlier build stored<br/>
/// still reads back with nothing lost, as Compze's serialization samples and a migration of a domain database check it.</summary>
public interface IStoredJson
{
   //review-naming: IStoredJson, and its members WhatTheRewriteLost and MembersIn.

   ///<summary>The stored JSON of <paramref name="typeMap"/>'s types, stored at the versions the build declares, as<br/>
   /// <see cref="ICompzeSerializer.For"/>'s serializer writes it.</summary>
   ///<param name="typeMap">The types' identities, which the <c>$type</c>s of the JSON name.</param>
   ///<param name="isAnAbsenceOfAValue">Whether a value of a type, which its <c>$type</c> names, is an absence of a value, as Compze's<br/>
   /// <c>Option&lt;T&gt;.None</c> is: a member that holds one holds no value.</param>
   static IStoredJson Of(ITypeMap typeMap, Func<Type, bool> isAnAbsenceOfAValue) => new StoredJson(TypesInStoredJson.AtTheBuildsVersions(typeMap), isAnAbsenceOfAValue);

   ///<summary>The stored JSON of <paramref name="typeMap"/>'s types, stored at <paramref name="versions"/>, as <see cref="ICompzeSerializer.At"/>'s<br/>
   /// serializer at them writes it, and reads it: compared with a rewrite at the versions the build declares.</summary>
   ///<param name="versions">The versions the JSON was stored at.</param>
   ///<param name="typeMap">The types' identities, which the <c>$type</c>s of the JSON name.</param>
   ///<param name="isAnAbsenceOfAValue">Whether a value of a type, which its <c>$type</c> names, is an absence of a value, as Compze's<br/>
   /// <c>Option&lt;T&gt;.None</c> is: a member that holds one holds no value.</param>
   static IStoredJson At(SerializedDataVersions versions, ITypeMap typeMap, Func<Type, bool> isAnAbsenceOfAValue) =>
      new StoredJson(TypesInStoredJson.At(versions, typeMap), isAnAbsenceOfAValue);

   ///<summary>As <see cref="At"/>, for JSON that <see cref="ICompzeSerializer.SkippingUnknownMembersAt"/>'s serializer reads: a stored member<br/>
   /// that the type doesn't have at <paramref name="versions"/> is skipped on purpose, and no loss.</summary>
   ///<param name="versions">The versions the JSON was stored at.</param>
   ///<param name="typeMap">The types' identities, which the <c>$type</c>s of the JSON name.</param>
   ///<param name="isAnAbsenceOfAValue">Whether a value of a type, which its <c>$type</c> names, is an absence of a value, as Compze's<br/>
   /// <c>Option&lt;T&gt;.None</c> is: a member that holds one holds no value.</param>
   static IStoredJson SkippingUnknownMembersAt(SerializedDataVersions versions, ITypeMap typeMap, Func<Type, bool> isAnAbsenceOfAValue) =>
      new StoredJson(TypesInStoredJson.SkippingUnknownMembersAt(versions, typeMap), isAnAbsenceOfAValue);

   ///<summary>A line for each member of <paramref name="stored"/>, JSON of a <paramref name="type"/>, that <paramref name="rewritten"/>, the<br/>
   /// JSON written again of what was read of it at the versions the build declares, lost: with what was stored and what came back.</summary>
   ///<remarks>No loss: member order and formatting; members stored as null; members only the rewritten JSON holds; a member renamed since<br/>
   /// <paramref name="stored"/> was stored, which <paramref name="rewritten"/> holds under its current name; and members the reader skips on<br/>
   /// purpose: those the type of their object declares removed, with <see cref="RemovedMembersAttribute"/>, or with<br/>
   /// <see cref="RemovedMemberAttribute"/> in a version after the stored JSON's, and, for <see cref="SkippingUnknownMembersAt"/>, those the<br/>
   /// type doesn't have. Items of arrays are compared in order, numbers by their value, and the <c>$type</c>s by the types they resolve to, so<br/>
   /// that a retired type id and the id of the type it is read as are the same.</remarks>
   IReadOnlyList<string> WhatTheRewriteLost(Type type, string stored, string rewritten);

   ///<summary>Each member <paramref name="json"/>, stored as a <paramref name="type"/>, holds, of the type it is a member of, wherever that type<br/>
   /// sits in it: as a member, in a collection, or behind an interface. A dictionary's keys are its data, not members.</summary>
   ///<remarks>A member renamed since <paramref name="json"/> was stored is listed by its current name, so that what is stored under each of its<br/>
   /// names counts for the one member: its <see cref="StoredMember.Name"/> is the current name, and its <see cref="StoredMember.Path"/> holds<br/>
   /// the names it is stored under.</remarks>
   IReadOnlyList<StoredMember> MembersIn(Type type, string json);
}

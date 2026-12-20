using System.Reflection;
using Compze.Contracts;
using Compze.SerializedData;
using static Compze.Contracts.Contract;

namespace Compze.Internals.Serialization._private;

///<summary>A change to how a type is serialized, declared where it was made, with the version of its assembly's serialized data that it<br/>
/// was made in: a member renamed from <see cref="Name"/>, declared with <see cref="RenamedFromAttribute"/>, or a member named<br/>
/// <see cref="Name"/> removed, declared with <see cref="RemovedMemberAttribute"/>.</summary>
///<remarks>The version is one of the assembly that holds the declaration: a rename declared on an interface's property versions with<br/>
/// the interface's assembly, and a member removed from a base type with the base type's.</remarks>
sealed class DeclaredChange : IEquatable<DeclaredChange>
{
   DeclaredChange(string name, int version, Assembly assembly, string declaration)
   {
      Name = name;
      Version = version;
      Assembly = assembly;
      Declaration = declaration;
      AssertValid();
   }

   ///<summary>The rename that <paramref name="renamedFrom"/>, on <paramref name="member"/>, declares.</summary>
   internal static DeclaredChange RenameOf(MemberInfo member, RenamedFromAttribute renamedFrom) =>
      new(renamedFrom.PreviousName, renamedFrom.Version, member.DeclaringType!.Assembly,
          $"""[RenamedFrom("{renamedFrom.PreviousName}", version: {renamedFrom.Version})] on {member.DeclaringType.FullName}.{member.Name}""");

   ///<summary>The removal that <paramref name="removedMember"/>, on <paramref name="type"/>, declares.</summary>
   internal static DeclaredChange RemovalFrom(Type type, RemovedMemberAttribute removedMember) =>
      new(removedMember.Name, removedMember.Version, type.Assembly,
          $"""[RemovedMember("{removedMember.Name}", version: {removedMember.Version})] on {type.FullName}""");

   ///<summary>The name the member was serialized as before <see cref="Version"/>: a renamed member's previous name, or a removed member's name.</summary>
   internal string Name { get; }

   ///<summary>The version of <see cref="Assembly"/>'s serialized data that the change was made in.</summary>
   internal int Version { get; }

   ///<summary>The assembly that holds the declaration, whose serialized data <see cref="Version"/> is a version of.</summary>
   internal Assembly Assembly { get; }

   ///<summary>The declaration and where it is, for messages, such as <c>[RenamedFrom("Kept", version: 9)] on Orders.Receipt.Accepted</c>.</summary>
   internal string Declaration { get; }

   ///<summary>Whether data serialized at <paramref name="versions"/> was serialized before the change: <see cref="Version"/> is above the<br/>
   /// version that <paramref name="versions"/> gives <see cref="Assembly"/>.</summary>
   internal bool AppliesAt(SerializedDataVersions versions) => Version > versions.VersionOf(Assembly);

   void AssertValid()
   {
      var assemblyName = Assembly.GetName().Name;
      var declaredVersion = Assembly.GetCustomAttribute<SerializedDataVersionAttribute>()?.Version;
      State.Assert(declaredVersion != null,
                   () => $"{Declaration} declares a change in version {Version}, and its assembly, {assemblyName}, declares no serialized data version. "
                       + $"Declare the version of the assembly's latest change: [assembly: SerializedDataVersion({Math.Max(Version, 1)})]");
      State.Assert(Version >= 1,
                   () => $"{Declaration} declares a change in version {Version}, and a version is 1 or above. "
                       + $"Declare the version of {assemblyName}'s serialized data that the change was made in.");
      State.Assert(Version <= declaredVersion,
                   () => $"{Declaration} declares a change in version {Version}, above the version that its assembly, {assemblyName}, declares: "
                       + $"{declaredVersion}. Raise the assembly's version to that of its latest change, [assembly: SerializedDataVersion({Version})], "
                       + "or correct the declaration's version.");
   }

   public bool Equals(DeclaredChange? other) => other is not null && Name == other.Name && Version == other.Version && Assembly == other.Assembly;

   public override bool Equals(object? obj) => Equals(obj as DeclaredChange);

   public override int GetHashCode() => HashCode.Combine(Name, Version, Assembly);
}

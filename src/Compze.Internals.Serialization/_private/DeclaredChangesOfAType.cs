using System.Reflection;
using System.Text.Json.Serialization.Metadata;
using Compze.Contracts;
using Compze.SerializedData;
using static Compze.Contracts.Contract;

namespace Compze.Internals.Serialization._private;

///<summary>The changes declared to how a type is serialized: the renames of its members, declared with <see cref="RenamedFromAttribute"/>,<br/>
/// and the members removed from it and its base types, declared with <see cref="RemovedMemberAttribute"/>. It gives the type's members the<br/>
/// names they were serialized as at given versions, and refuses declarations that would give two members one name.</summary>
sealed class DeclaredChangesOfAType
{
   readonly JsonTypeInfo _typeInfo;
   readonly IReadOnlyList<JsonPropertyInfo> _members;
   readonly IReadOnlyDictionary<JsonPropertyInfo, DeclaredRenames> _renamesOfMembers;
   readonly IReadOnlyList<DeclaredChange> _removals;
   readonly IReadOnlySet<string> _removedAtEveryVersion;
   readonly AssembliesOfDeclaredChanges _assemblies;

   DeclaredChangesOfAType(JsonTypeInfo typeInfo, IReadOnlyDictionary<JsonPropertyInfo, DeclaredRenames> renamesOfMembers, IReadOnlyList<DeclaredChange> removals)
   {
      _typeInfo = typeInfo;
      _members = [..typeInfo.Properties.Where(it => !it.IsExtensionData)];
      _renamesOfMembers = renamesOfMembers;
      _removals = removals;
      _removedAtEveryVersion = RemovedMembersAttribute.NamesRemovedFrom(typeInfo.Type);
      _assemblies = new AssembliesOfDeclaredChanges([..renamesOfMembers.Values.SelectMany(it => it.Renames), ..removals]);
   }

   ///<summary>The changes declared to the type of <paramref name="typeInfo"/>, an object's contract, or null when none is. Refuses an<br/>
   /// invalid declaration.</summary>
   internal static DeclaredChangesOfAType? Of(JsonTypeInfo typeInfo)
   {
      var renamesOfMembers = RenamesOfTheMembersOf(typeInfo);
      var removals = RemovalsFrom(typeInfo.Type);
      return renamesOfMembers.Count == 0 && removals.Count == 0 ? null : new DeclaredChangesOfAType(typeInfo, renamesOfMembers, removals);
   }

   ///<summary>Refuses declarations of an assembly that isn't one of <paramref name="assembliesOfTheTypeMap"/>, the assemblies the type map<br/>
   /// has types of: a domain database records the versions of those alone, so it would record none that the declarations are of.</summary>
   internal void RefuseAssembliesTheTypeMapHasNoTypeOf(IReadOnlySet<Assembly> assembliesOfTheTypeMap) =>
      _assemblies.RefuseThoseNotAmong(assembliesOfTheTypeMap, _typeInfo.Type);

   ///<summary>Refuses declarations that give two members of the type one name at a version its assemblies support: from each one's<br/>
   /// <see cref="SerializedDataVersionAttribute.MinimumSupportedVersion"/> to its <see cref="SerializedDataVersionAttribute.Version"/>,<br/>
   /// in every combination of them, so that a migration from any of them can read what was stored.</summary>
   internal void RefuseAmbiguousNamesAtEachSupportedVersion()
   {
      foreach(var versions in _assemblies.EachSupportedCombinationOfVersions()) RefuseAmbiguousNamesAt(versions);
   }

   ///<summary>Gives each member the name it was serialized as at <paramref name="versions"/>, and skips a stored member that was removed in a<br/>
   /// later version. Refuses declarations that give two members one name at <paramref name="versions"/>, which may be versions the<br/>
   /// assemblies no longer support.</summary>
   internal void ApplyAt(SerializedDataVersions versions)
   {
      RefuseAmbiguousNamesAt(versions);

      foreach(var (property, renames) in _renamesOfMembers)
         if(renames.PreviousNameAt(versions) is {} previousName) property.Name = previousName;

      foreach(var removedName in RemovalsThatApplyAt(versions).Select(it => it.Name).Distinct())
         HonourRemovedMembers.Skip(_typeInfo, removedName);
   }

   ///<summary>Refuses declarations that give two members of the type one name at <paramref name="versions"/>: two members serialized as<br/>
   /// one name, or a member serialized as the name of a member removed in a later version, or at every version.</summary>
   void RefuseAmbiguousNamesAt(SerializedDataVersions versions)
   {
      var members = MembersAt(versions);
      RefuseOneNameForTwoMembers(members, versions);
      RefuseMembersNamedAsOnesRemovedLater(members, versions);
      RefuseRenamesToNamesRemovedAtEveryVersion(members, versions);
   }

   void RefuseOneNameForTwoMembers(IReadOnlyList<MemberAtVersions> members, SerializedDataVersions versions)
   {
      var shared = members.GroupBy(it => it.Name).FirstOrDefault(IsGivenToMoreThanOneMemberByARename);
      State.Assert(shared == null,
                   $"At {_assemblies.Describe(versions)}, {_typeInfo.Type.FullName} has more than one member serialized as {shared!.Key}: "
                 + $"{string.Join(" and ", shared.Select(it => it.MemberName))}, so what was stored at that version can't be read. {_assemblies.HowToCorrect(versions)}");

      static bool IsGivenToMoreThanOneMemberByARename(IGrouping<string, MemberAtVersions> named) => named.Count() > 1 && named.Any(it => it.WasRenamed);
   }

   void RefuseMembersNamedAsOnesRemovedLater(IReadOnlyList<MemberAtVersions> members, SerializedDataVersions versions)
   {
      foreach(var removal in RemovalsThatApplyAt(versions))
      {
         var namedAsRemoved = members.FirstOrDefault(it => it.Name == removal.Name);
         State.Assert(namedAsRemoved == null,
                      $"At {_assemblies.Describe(versions)}, {_typeInfo.Type.FullName}'s member {namedAsRemoved!.MemberName} is serialized as {removal.Name}, which "
                    + $"{removal.Declaration} declares removed, so what was stored as {removal.Name} at that version can't be read. {_assemblies.HowToCorrect(versions)}");
      }
   }

   void RefuseRenamesToNamesRemovedAtEveryVersion(IReadOnlyList<MemberAtVersions> members, SerializedDataVersions versions)
   {
      var renamedAsRemoved = members.FirstOrDefault(it => it.WasRenamed && _removedAtEveryVersion.Contains(it.Name));
      State.Assert(renamedAsRemoved == null,
                   $"At {_assemblies.Describe(versions)}, {_typeInfo.Type.FullName}'s member {renamedAsRemoved!.MemberName} is serialized as {renamedAsRemoved.Name}, which "
                 + $"""[RemovedMembers("{renamedAsRemoved.Name}")] names as removed at every version. {_assemblies.HowToCorrect(versions)}""");
   }

   IReadOnlyList<MemberAtVersions> MembersAt(SerializedDataVersions versions) => [.._members.Select(it => new MemberAtVersions(it, PreviousNameAt(it, versions)))];

   string? PreviousNameAt(JsonPropertyInfo property, SerializedDataVersions versions) =>
      _renamesOfMembers.TryGetValue(property, out var renames) ? renames.PreviousNameAt(versions) : null;

   IEnumerable<DeclaredChange> RemovalsThatApplyAt(SerializedDataVersions versions) => _removals.Where(it => it.AppliesAt(versions));

   ///<summary>The renames declared of each member of the type of <paramref name="typeInfo"/> that has any.</summary>
   static IReadOnlyDictionary<JsonPropertyInfo, DeclaredRenames> RenamesOfTheMembersOf(JsonTypeInfo typeInfo)
   {
      var renamedInterfaceProperties = RenamedInterfaceProperties.Of(typeInfo.Type);
      var renamesOfMembers = new Dictionary<JsonPropertyInfo, DeclaredRenames>(ReferenceEqualityComparer.Instance);
      foreach(var property in typeInfo.Properties)
         if(property.AttributeProvider is MemberInfo member && DeclaredRenames.Of(typeInfo.Type, member, renamedInterfaceProperties) is {} renames)
            renamesOfMembers.Add(property, renames);

      return renamesOfMembers;
   }

   ///<summary>The members removed from <paramref name="type"/> and its base types, each declared on the type it was removed from.</summary>
   static IReadOnlyList<DeclaredChange> RemovalsFrom(Type type)
   {
      var removals = new List<DeclaredChange>();
      for(var declaredOn = type; declaredOn != null; declaredOn = declaredOn.BaseType)
         removals.AddRange(declaredOn.GetCustomAttributes<RemovedMemberAttribute>(inherit: false).Select(it => DeclaredChange.RemovalFrom(declaredOn, it)));
      return removals;
   }

   ///<summary>A member of the type, with the name it is serialized as at a version.</summary>
   sealed class MemberAtVersions
   {
      readonly JsonPropertyInfo _property;
      readonly string? _previousName;

      internal MemberAtVersions(JsonPropertyInfo property, string? previousName)
      {
         _property = property;
         _previousName = previousName;
      }

      internal string Name => _previousName ?? _property.Name;

      internal bool WasRenamed => _previousName != null;

      internal string MemberName => (_property.AttributeProvider as MemberInfo)?.Name ?? _property.Name;
   }
}

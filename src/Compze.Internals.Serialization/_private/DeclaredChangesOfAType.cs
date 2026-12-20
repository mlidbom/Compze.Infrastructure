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
   readonly Type _type;
   readonly IReadOnlyList<JsonPropertyInfo> _members;
   readonly IReadOnlyDictionary<JsonPropertyInfo, DeclaredRenames> _renamesOfMembers;
   readonly IReadOnlyList<DeclaredChange> _removals;
   readonly IReadOnlySet<string> _removedAtEveryVersion;

   DeclaredChangesOfAType(JsonTypeInfo typeInfo, IReadOnlyDictionary<JsonPropertyInfo, DeclaredRenames> renamesOfMembers, IReadOnlyList<DeclaredChange> removals)
   {
      _type = typeInfo.Type;
      _members = [..typeInfo.Properties.Where(it => !it.IsExtensionData)];
      _renamesOfMembers = renamesOfMembers;
      _removals = removals;
      _removedAtEveryVersion = RemovedMembersAttribute.NamesRemovedFrom(_type);
   }

   ///<summary>The changes declared to the type of <paramref name="typeInfo"/>, an object's contract, or null when none is. Refuses an<br/>
   /// invalid declaration.</summary>
   internal static DeclaredChangesOfAType? Of(JsonTypeInfo typeInfo)
   {
      var renamedInterfaceProperties = RenamedInterfaceProperties.Of(typeInfo.Type);
      var renamesOfMembers = new Dictionary<JsonPropertyInfo, DeclaredRenames>(ReferenceEqualityComparer.Instance);
      foreach(var property in typeInfo.Properties)
         if(property.AttributeProvider is MemberInfo member && DeclaredRenames.Of(typeInfo.Type, member, renamedInterfaceProperties) is {} renames)
            renamesOfMembers.Add(property, renames);

      var removals = RemovalsFrom(typeInfo.Type);
      return renamesOfMembers.Count == 0 && removals.Count == 0 ? null : new DeclaredChangesOfAType(typeInfo, renamesOfMembers, removals);
   }

   ///<summary>Refuses declarations that give two members of the type one name at a version its assemblies support: from each one's<br/>
   /// <see cref="SerializedDataVersionAttribute.MinimumSupportedVersion"/> to its <see cref="SerializedDataVersionAttribute.Version"/>,<br/>
   /// in every combination of them, so that a migration from any of them can read what was stored.</summary>
   internal void RefuseAmbiguousNamesAtEachSupportedVersion()
   {
      foreach(var versions in EachSupportedCombinationOfVersions()) RefuseAmbiguousNamesAt(versions);
   }

   ///<summary>Refuses declarations that give two members of the type one name at <paramref name="versions"/>: two members serialized as<br/>
   /// one name, or a member serialized as the name of a member removed in a later version.</summary>
   internal void RefuseAmbiguousNamesAt(SerializedDataVersions versions)
   {
      var members = _members.Select(it => new MemberAtVersions(it, PreviousNameAt(it, versions))).ToList();
      var shared = members.GroupBy(it => it.Name).FirstOrDefault(it => it.Count() > 1 && it.Any(member => member.WasRenamed));
      State.Assert(shared == null,
                   () => $"At {Describe(versions)}, {_type.FullName} has more than one member serialized as {shared!.Key}: "
                       + $"{string.Join(" and ", shared.Select(it => it.MemberName))}, so what was stored at that version can't be read. {HowToCorrect(versions)}");

      foreach(var removal in _removals.Where(it => it.AppliesAt(versions)))
      {
         var namedAsRemoved = members.FirstOrDefault(it => it.Name == removal.Name);
         State.Assert(namedAsRemoved == null,
                      () => $"At {Describe(versions)}, {_type.FullName}'s member {namedAsRemoved!.MemberName} is serialized as {removal.Name}, which "
                          + $"{removal.Declaration} declares removed, so what was stored as {removal.Name} at that version can't be read. {HowToCorrect(versions)}");
      }

      var renamedAsRemoved = members.FirstOrDefault(it => it.WasRenamed && _removedAtEveryVersion.Contains(it.Name));
      State.Assert(renamedAsRemoved == null,
                   () => $"At {Describe(versions)}, {_type.FullName}'s member {renamedAsRemoved!.MemberName} is serialized as {renamedAsRemoved.Name}, which "
                       + $"""[RemovedMembers("{renamedAsRemoved.Name}")] names as removed at every version. {HowToCorrect(versions)}""");
   }

   ///<summary>Gives each member the name it was serialized as at <paramref name="versions"/>, and skips a stored member that was removed in a<br/>
   /// later version.</summary>
   internal void ApplyAt(JsonTypeInfo typeInfo, SerializedDataVersions versions)
   {
      foreach(var (property, renames) in _renamesOfMembers)
         if(renames.PreviousNameAt(versions) is {} previousName) property.Name = previousName;

      foreach(var removedName in _removals.Where(it => it.AppliesAt(versions)).Select(it => it.Name).Distinct())
         HonourRemovedMembers.Skip(typeInfo, removedName);
   }

   string? PreviousNameAt(JsonPropertyInfo property, SerializedDataVersions versions) =>
      _renamesOfMembers.TryGetValue(property, out var renames) ? renames.PreviousNameAt(versions) : null;

   IEnumerable<DeclaredChange> Changes => _renamesOfMembers.Values.SelectMany(it => it.Renames).Concat(_removals);

   IReadOnlyList<Assembly> AssembliesOfTheChanges => [..Changes.Select(it => it.Assembly).Distinct().OrderBy(it => it.GetName().Name, StringComparer.Ordinal)];

   ///<summary>Each combination of the versions of the changes' assemblies at which a member's name differs from the name it has at the<br/>
   /// versions next to it, among the versions each assembly supports.</summary>
   IEnumerable<SerializedDataVersions> EachSupportedCombinationOfVersions()
   {
      IEnumerable<IEnumerable<KeyValuePair<string, int>>> combinations = [[]];
      foreach(var assembly in AssembliesOfTheChanges)
      {
         var versions = SupportedVersionsWhereNamesDiffer(assembly);
         combinations = combinations.SelectMany(combination => versions.Select(version => combination.Append(KeyValuePair.Create(assembly.GetName().Name!, version))));
      }

      return combinations.Select(SerializedDataVersions.From);
   }

   ///<summary>The versions that <paramref name="assembly"/> supports at which a member's name may differ from its name at the version above:<br/>
   /// the version before each change of the assembly's, its minimum supported version and its version.</summary>
   IReadOnlyList<int> SupportedVersionsWhereNamesDiffer(Assembly assembly)
   {
      var declared = assembly.GetCustomAttribute<SerializedDataVersionAttribute>()!;
      return [..Changes.Where(it => it.Assembly == assembly)
                       .Select(it => it.Version - 1)
                       .Append(declared.MinimumSupportedVersion)
                       .Append(declared.Version)
                       .Where(it => it >= declared.MinimumSupportedVersion && it <= declared.Version)
                       .Distinct()];
   }

   string Describe(SerializedDataVersions versions) =>
      string.Join(" and ", AssembliesOfTheChanges.Select(it => $"version {versions.VersionOf(it)} of {it.GetName().Name}'s serialized data"));

   string HowToCorrect(SerializedDataVersions versions) =>
      AssembliesOfTheChanges is [var assembly]
         ? "Correct the declarations, or, once every database is migrated past that version, raise the assembly's minimum supported version past it: "
         + $"[assembly: SerializedDataVersion({assembly.GetCustomAttribute<SerializedDataVersionAttribute>()!.Version}, MinimumSupportedVersion = {versions.VersionOf(assembly) + 1})]"
         : "Correct the declarations, or, once every database is migrated past that version, raise the assemblies' minimum supported versions past it.";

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

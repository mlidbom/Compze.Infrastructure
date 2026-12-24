using System.Reflection;
using Compze.Internals.Contracts;
using Compze.SerializedData;
using Compze.TypeIdentifiers;
using static Compze.Internals.Contracts.Contract;

namespace Compze.Internals.Serialization._private;

///<summary>The assemblies whose serialized data the changes declared to a type are versions of, with the versions each supports: from its<br/>
/// <see cref="SerializedDataVersionAttribute.MinimumSupportedVersion"/> to its <see cref="SerializedDataVersionAttribute.Version"/>.</summary>
sealed class AssembliesOfDeclaredChanges
{
   readonly IReadOnlyList<DeclaredChange> _changes;
   readonly IReadOnlyList<Assembly> _assemblies;

   internal AssembliesOfDeclaredChanges(IReadOnlyList<DeclaredChange> changes)
   {
      _changes = changes;
      _assemblies = [..changes.Select(it => it.Assembly).Distinct().OrderBy(it => it.GetName().Name, StringComparer.Ordinal)];
   }

   ///<summary>Refuses changes to <paramref name="type"/> declared outside <paramref name="assembliesOfTheTypeMap"/>.</summary>
   internal void RefuseThoseNotAmong(IReadOnlySet<Assembly> assembliesOfTheTypeMap, Type type)
   {
      var missing = _assemblies.FirstOrDefault(it => !assembliesOfTheTypeMap.Contains(it));
      State.Assert(missing == null,
                   $"{type.FullName} has changes declared in {missing!.GetName().Name}, but the type map does not include {missing.GetName().Name}. "
                 + $"A domain database would never record its serialized data version. Include the assembly with "
                 + $"{nameof(TypeMapBuilder)}.{nameof(TypeMapBuilder.MapTypesFromAssembly)}, even if its mapper maps no types, or declare it stable-named.");
   }

   ///<summary>Each combination of the assemblies' supported versions at which a member's name may differ from the name it has at the<br/>
   /// versions next to it.</summary>
   internal IEnumerable<SerializedDataVersions> EachSupportedCombinationOfVersions()
   {
      IEnumerable<IEnumerable<KeyValuePair<string, int>>> combinations = [[]];
      foreach(var assembly in _assemblies)
      {
         var versions = SupportedVersionsWhereNamesDiffer(assembly);
         combinations = combinations.SelectMany(combination => versions.Select(version => combination.Append(KeyValuePair.Create(assembly.GetName().Name!, version))));
      }

      return combinations.Select(SerializedDataVersions.From);
   }

   ///<summary>The assemblies' <paramref name="versions"/>, as messages name them: <c>version 4 of Orders.Domain's serialized data and version 3<br/>
   /// of Orders.Tapi's serialized data</c>.</summary>
   internal string Describe(SerializedDataVersions versions) =>
      string.Join(" and ", _assemblies.Select(it => $"version {versions.GetVersion(it)} of {it.GetName().Name}'s serialized data"));

   ///<summary>How to correct declarations refused at <paramref name="versions"/>, for a message: correct them, or raise the minimum supported<br/>
   /// version past <paramref name="versions"/> once no database is at them any longer.</summary>
   internal string HowToCorrect(SerializedDataVersions versions) =>
      _assemblies is [var assembly]
         ? "Correct the declarations, or, once every database is migrated past that version, raise the assembly's minimum supported version past it: "
         + $"[assembly: SerializedDataVersion({DeclaredVersionOf(assembly).Version}, MinimumSupportedVersion = {versions.GetVersion(assembly) + 1})]"
         : "Correct the declarations, or, once every database is migrated past that version, raise the assemblies' minimum supported versions past it.";

   ///<summary>The versions that <paramref name="assembly"/> supports at which a member's name may differ from its name at the version above:<br/>
   /// the version before each change of the assembly's, its minimum supported version and its version.</summary>
   IReadOnlyList<int> SupportedVersionsWhereNamesDiffer(Assembly assembly)
   {
      var declared = DeclaredVersionOf(assembly);
      return [.._changes.Where(it => it.Assembly == assembly)
                        .Select(it => it.Version - 1)
                        .Append(declared.MinimumSupportedVersion)
                        .Append(declared.Version)
                        .Where(IsSupported)
                        .Distinct()];

      bool IsSupported(int version) => version >= declared.MinimumSupportedVersion && version <= declared.Version;
   }

   ///<summary>The version <paramref name="assembly"/> declares: every assembly that a valid <see cref="DeclaredChange"/> is of declares one.</summary>
   static SerializedDataVersionAttribute DeclaredVersionOf(Assembly assembly) => assembly.GetCustomAttribute<SerializedDataVersionAttribute>()!;
}

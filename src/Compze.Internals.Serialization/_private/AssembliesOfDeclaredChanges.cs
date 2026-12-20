using System.Reflection;
using Compze.Contracts;
using Compze.SerializedData;
using static Compze.Contracts.Contract;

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

   ///<summary>Refuses each of the assemblies that isn't one of <paramref name="assembliesOfTheTypeMap"/>, the assemblies the type map has<br/>
   /// types of, as declarations of the changes to <paramref name="type"/>.</summary>
   internal void RefuseThoseNotAmong(IReadOnlySet<Assembly> assembliesOfTheTypeMap, Type type)
   {
      var unmapped = _assemblies.FirstOrDefault(it => !assembliesOfTheTypeMap.Contains(it));
      State.Assert(unmapped == null,
                   $"{type.FullName} has changes declared in {unmapped!.GetName().Name}, which declares a serialized data version, and the type map "
                 + $"has no type of {unmapped.GetName().Name}. A domain database records the version of each assembly that its type map has types "
                 + $"of, and no other, so no database would record the version that {type.FullName}'s data is at. Map a type of "
                 + $"{unmapped.GetName().Name}, or declare it stable-named.");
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
      string.Join(" and ", _assemblies.Select(it => $"version {versions.VersionOf(it)} of {it.GetName().Name}'s serialized data"));

   ///<summary>How to correct declarations refused at <paramref name="versions"/>, for a message: correct them, or raise the minimum supported<br/>
   /// version past <paramref name="versions"/> once no database is at them any longer.</summary>
   internal string HowToCorrect(SerializedDataVersions versions) =>
      _assemblies is [var assembly]
         ? "Correct the declarations, or, once every database is migrated past that version, raise the assembly's minimum supported version past it: "
         + $"[assembly: SerializedDataVersion({DeclaredVersionOf(assembly).Version}, MinimumSupportedVersion = {versions.VersionOf(assembly) + 1})]"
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

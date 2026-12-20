using System.Reflection;
using Compze.Contracts;
using Compze.Internals.Serialization;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.SerializedData;
using Compze.TypeIdentifiers;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>What a container's build declares of the serialized data of the assemblies the container maps types of: each one's version and<br/>
/// the oldest version it can migrate from, as its <see cref="SerializedDataVersionAttribute"/> declares them, unless a specification<br/>
/// overrides them.</summary>
sealed class SerializedDataOfTheBuild
{
   readonly IReadOnlyDictionary<string, Declaration> _declarationByAssemblyName;

   internal SerializedDataOfTheBuild(ITypeMap typeMap, IEnumerable<SerializedDataVersionOverride> overrides)
   {
      var mappedAssemblies = typeMap.AssembliesOfItsTypes();
      var overridden = overrides.ToList();
      var overriddenTwice = overridden.GroupBy(it => it.Assembly).FirstOrDefault(it => it.Count() > 1);
      Argument.Assert(overriddenTwice is null,
                      () => $"The container overrides the serialized data version of {NameOf(overriddenTwice!.Key)} {overriddenTwice.Count()} times: override it once.");
      var overrideByAssembly = overridden.ToDictionary(it => it.Assembly);
      foreach(var assembly in overrideByAssembly.Keys)
         Argument.Assert(mappedAssemblies.Contains(assembly),
                         () => $"The container overrides the serialized data version of {NameOf(assembly)}, whose types it doesn't map: map them, or override the version of an assembly that it maps.");

      _declarationByAssemblyName = mappedAssemblies.Select(assembly => overrideByAssembly.TryGetValue(assembly, out var declaredInstead)
                                                                          ? new Declaration(NameOf(assembly), declaredInstead.Version, declaredInstead.MinimumSupportedVersion)
                                                                          : Declaration.Of(assembly))
                                                   .ToDictionary(it => it.AssemblyName, StringComparer.Ordinal);
      Versions = SerializedDataVersions.From(_declarationByAssemblyName.Values.Select(it => KeyValuePair.Create(it.AssemblyName, it.Version)));
   }

   ///<summary>The name of each assembly the container maps types of.</summary>
   internal IEnumerable<string> AssemblyNames => _declarationByAssemblyName.Keys;

   ///<summary>The version the build declares of each assembly the container maps types of.</summary>
   internal SerializedDataVersions Versions { get; }

   ///<summary>The oldest version of the assembly named <paramref name="assemblyName"/> that the build can migrate from.</summary>
   internal int MinimumSupportedVersionOf(string assemblyName) => _declarationByAssemblyName[assemblyName].MinimumSupportedVersion;

   static string NameOf(Assembly assembly) => assembly.GetName().Name!;

   sealed class Declaration
   {
      internal Declaration(string assemblyName, int version, int minimumSupportedVersion)
      {
         AssemblyName = assemblyName;
         Version = version;
         MinimumSupportedVersion = minimumSupportedVersion;
      }

      internal static Declaration Of(Assembly assembly) =>
         assembly.GetCustomAttribute<SerializedDataVersionAttribute>() is {} declared
            ? new Declaration(NameOf(assembly), declared.Version, declared.MinimumSupportedVersion)
            : new Declaration(NameOf(assembly), 0, 0);

      internal string AssemblyName { get; }
      internal int Version { get; }
      internal int MinimumSupportedVersion { get; }
   }
}

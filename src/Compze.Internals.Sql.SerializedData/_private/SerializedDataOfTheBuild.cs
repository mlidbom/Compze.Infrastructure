using System.Reflection;
using Compze.Internals.Contracts;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.SerializedData;
using Compze.TypeIdentifiers;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>For each assembly in <see cref="ITypeMap.Assemblies"/>, the serialized data version the build declares and the oldest version<br/>
/// it can migrate from. A specification can override the assembly's <see cref="SerializedDataVersionAttribute"/>.</summary>
sealed class SerializedDataOfTheBuild
{
   readonly IReadOnlyDictionary<string, Declaration> _declarationByAssemblyName;

   internal SerializedDataOfTheBuild(ITypeMap typeMap, IEnumerable<SerializedDataVersionOverride> overrides)
   {
      var overridden = overrides.ToList();
      var overriddenTwice = overridden.GroupBy(it => it.Assembly).FirstOrDefault(it => it.Count() > 1);
      Argument.Assert(overriddenTwice is null,
                      () => $"The container overrides the serialized data version of {NameOf(overriddenTwice!.Key)} {overriddenTwice.Count()} times: override it once.");
      var overrideByAssembly = overridden.ToDictionary(it => it.Assembly);
      foreach(var assembly in overrideByAssembly.Keys)
         Argument.Assert(typeMap.Assemblies.Contains(assembly),
                         () => $"The container overrides the serialized data version of {NameOf(assembly)}. Include that assembly in the container's type map or remove the override.");

      _declarationByAssemblyName = typeMap.Assemblies.Select(assembly => overrideByAssembly.TryGetValue(assembly, out var declaredInstead)
                                                                           ? new Declaration(NameOf(assembly), declaredInstead.Version, declaredInstead.MinimumSupportedVersion)
                                                                           : Declaration.Of(assembly))
                                                    .ToDictionary(it => it.AssemblyName, StringComparer.Ordinal);
      Versions = SerializedDataVersions.From(_declarationByAssemblyName.Values.Select(it => KeyValuePair.Create(it.AssemblyName, it.Version)));
   }

   ///<summary>Each assembly in <see cref="ITypeMap.Assemblies"/> by name, including those at version zero.</summary>
   internal IEnumerable<string> AssemblyNames => _declarationByAssemblyName.Keys;

   ///<summary>The versions the build declares for <see cref="ITypeMap.Assemblies"/>.</summary>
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

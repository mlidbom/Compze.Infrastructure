using System.Reflection;
using Compze.Internals.Contracts;
using Compze.SerializedData;

namespace Compze.Internals.Sql.Common._internal.SerializedData;

///<summary>What a container's build declares of an assembly's serialized data in place of the assembly's own<br/>
/// <see cref="SerializedDataVersionAttribute"/>: so that a specification runs the container as an earlier or a later build of the<br/>
/// assembly. Registered in the container's set of them by Compze.Sql.Testing.</summary>
sealed class SerializedDataVersionOverride
{
   internal SerializedDataVersionOverride(Assembly assembly, int version, int minimumSupportedVersion)
   {
      Argument.Assert(version >= 0 && minimumSupportedVersion >= 0 && minimumSupportedVersion <= version,
                      () => $"A build declares a version of {assembly.GetName().Name} at or above its minimum supported version, and neither below 0: not version {version} with minimum supported version {minimumSupportedVersion}.");
      Assembly = assembly;
      Version = version;
      MinimumSupportedVersion = minimumSupportedVersion;
   }

   ///<summary>The assembly whose declaration is overridden.</summary>
   internal Assembly Assembly { get; }

   ///<summary>The version the build declares instead of <see cref="SerializedDataVersionAttribute.Version"/>.</summary>
   internal int Version { get; }

   ///<summary>The minimum supported version the build declares instead of<br/>
   /// <see cref="SerializedDataVersionAttribute.MinimumSupportedVersion"/>.</summary>
   internal int MinimumSupportedVersion { get; }
}

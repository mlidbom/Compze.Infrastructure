using System.Reflection;
using System.Runtime.CompilerServices;

namespace Compze.Serialization.Testing._private;

static class StoredClasses
{
   ///<summary>The classes of <paramref name="assemblies"/> that may have instances to store.</summary>
   internal static IEnumerable<Type> GetConcreteClasses(IEnumerable<Assembly> assemblies) =>
      assemblies.SelectMany(it => it.GetTypes())
                .Where(it => it is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } && !it.IsDefined(typeof(CompilerGeneratedAttribute)));
}

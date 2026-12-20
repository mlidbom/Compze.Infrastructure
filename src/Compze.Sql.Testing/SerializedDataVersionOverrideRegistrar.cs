using Compze.DependencyInjection;
using Compze.DependencyInjection.Abstractions;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.SerializedData;

namespace Compze.Sql.Testing;

///<summary>Runs a container as an earlier or a later build of an assembly, as far as the serialized data versions of its domain database<br/>
/// are concerned: <see cref="OverrideSerializedDataVersionOfAssemblyContaining{T}"/>.</summary>
public static class SerializedDataVersionOverrideRegistrar
{
   extension(IComponentRegistrar @this)
   {
      ///<summary>Has the container run as a build in which the assembly containing <typeparamref name="T"/> declares<br/>
      /// <c>[assembly: SerializedDataVersion(<paramref name="version"/>, MinimumSupportedVersion = <paramref name="minimumSupportedVersion"/>)]</c>,<br/>
      /// in place of the <see cref="SerializedDataVersionAttribute"/> it declares: as the container checks its domain database's versions<br/>
      /// as it first uses it, records them, and migrates the database with <see cref="ISerializedDataMigrator"/>. For a specification of what<br/>
      /// a build does with a database that an earlier or a later build stored data in.</summary>
      ///<remarks>The container's type map must include the assembly in <c>ITypeMap.Assemblies</c>, even if its mapper maps no types.</remarks>
      ///<remarks>The container's serializers still ignore every declaration, as any build's do: a specification that needs data stored as an<br/>
      /// earlier build stored it writes it so itself.</remarks>
      ///<typeparam name="T">Any type of the assembly.</typeparam>
      public IComponentRegistrar OverrideSerializedDataVersionOfAssemblyContaining<T>(int version, int minimumSupportedVersion = 0)
      {
         //review-naming: OverrideSerializedDataVersionOfAssemblyContaining, after RequireMappedTypesFromAssemblyContaining of Compze.TypeIdentifiers.DependencyInjection.
         //todo: In a container where no store calls SerializedDataStore, nothing reads the override, and it does nothing without a word.
         return @this.Register(Singleton.ForSet<SerializedDataVersionOverride>().Instance(new SerializedDataVersionOverride(typeof(T).Assembly, version, minimumSupportedVersion)));
      }
   }
}

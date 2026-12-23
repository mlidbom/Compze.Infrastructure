using System.Reflection;
using System.Reflection.Emit;
using Compze.SerializedData;
using Compze.TypeIdentifiers;

namespace Compze.Sql.Specifications.TestInfrastructure;

///<summary>An assembly of an application, which declares a version of its serialized data and maps no types. A type map can include it, and<br/>
/// a domain database then records its version.</summary>
static class AssemblyWithNoTypes
{
   internal static Assembly Declaring(string name, int serializedDataVersion) => MappedBy<MapsNoTypes>(name, serializedDataVersion);

   static Assembly MappedBy<TMapper>(string name, int serializedDataVersion) where TMapper : IAssemblyTypeMapper, new()
   {
      var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.RunAndCollect);
      assembly.SetCustomAttribute(new CustomAttributeBuilder(typeof(SerializedDataVersionAttribute).GetConstructor([typeof(int)])!, [serializedDataVersion]));
      assembly.SetCustomAttribute(new CustomAttributeBuilder(typeof(AssemblyTypeMapperAttribute).GetConstructor([typeof(Type)])!, [typeof(TMapper)]));
      return assembly;
   }

   sealed class MapsNoTypes : IAssemblyTypeMapper
   {
      public void Map(IAssemblyTypeMappingRegistrar registrar) {}
   }
}

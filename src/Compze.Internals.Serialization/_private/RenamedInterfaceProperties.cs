using System.Reflection;
using Compze.SerializedData;

namespace Compze.Internals.Serialization._private;

///<summary>The properties of a type's interfaces that <see cref="RenamedFromAttribute"/> declares renamed, each with the accessor of the<br/>
/// type that implements it: a rename declared on an interface's property applies to that property in every class that implements it.</summary>
sealed class RenamedInterfaceProperties
{
   readonly IReadOnlyList<(MethodInfo Implementation, PropertyInfo InterfaceProperty)> _implemented;

   RenamedInterfaceProperties(IReadOnlyList<(MethodInfo Implementation, PropertyInfo InterfaceProperty)> implemented) => _implemented = implemented;

   ///<summary>The renamed properties of <paramref name="type"/>'s interfaces.</summary>
   internal static RenamedInterfaceProperties Of(Type type) =>
      new(type.IsInterface
             ? []
             : [..type.GetInterfaces()
                      .Where(it => it.GetProperties().Any(IsRenamed))
                      .Select(type.GetInterfaceMap)
                      .SelectMany(map => map.InterfaceType.GetProperties()
                                            .Where(IsRenamed)
                                            .Select(property => (Implementation: ImplementationOf(map, property.GetMethod ?? property.SetMethod), property))
                                            .Where(it => it.Implementation is not null)
                                            .Select(it => (it.Implementation!, it.property)))]);

   ///<summary>The renamed interface properties that <paramref name="member"/> implements.</summary>
   internal IEnumerable<PropertyInfo> ImplementedBy(MemberInfo member) =>
      member is PropertyInfo property && (property.GetMethod ?? property.SetMethod) is {} accessor
         ? _implemented.Where(it => it.Implementation.HasSameMetadataDefinitionAs(accessor)).Select(it => it.InterfaceProperty)
         : [];

   static bool IsRenamed(PropertyInfo property) => property.IsDefined(typeof(RenamedFromAttribute), inherit: false);

   static MethodInfo? ImplementationOf(InterfaceMapping map, MethodInfo? interfaceAccessor) =>
      interfaceAccessor is not null && Array.IndexOf(map.InterfaceMethods, interfaceAccessor) is var index and >= 0 ? map.TargetMethods[index] : null;
}

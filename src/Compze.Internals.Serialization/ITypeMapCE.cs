using System.Reflection;
using Compze.TypeIdentifiers;

namespace Compze.Internals.Serialization;

///<summary>Extensions of Compze.TypeIdentifiers' <see cref="ITypeMap"/> for what Compze stores of a type map's types.</summary>
public static class ITypeMapCE
{
   //review-naming: ITypeMapCE and its AssembliesOfItsTypes.
   //todo:compze: AssembliesOfItsTypes belongs on ITypeMap in Compze.TypeIdentifiers, which knows what it maps. Once it has it, delete this
   //   class and call that, here and in Compze.Internals.Sql.SerializedData.

   extension(ITypeMap @this)
   {
      ///<summary>The assemblies that the map has types of: those of the types and generic type definitions it maps to a GUID of their own,<br/>
      /// and the assemblies it declares stable-named.</summary>
      ///<remarks>A domain database records the serialized data version of each, and Compze's serializer refuses a type whose declared<br/>
      /// changes are of an assembly that isn't one of them, since no database would record the version its data is at.</remarks>
      public IReadOnlySet<Assembly> AssembliesOfItsTypes() =>
         @this.TypesMappedToAGuidOfTheirOwn
              .Concat(@this.OpenGenericTypesMappedToAGuidOfTheirOwn)
              .Concat(@this.TypesOfTheAssembliesDeclaredStableNamed)
              .Select(it => it.Assembly)
              .ToHashSet();
   }
}

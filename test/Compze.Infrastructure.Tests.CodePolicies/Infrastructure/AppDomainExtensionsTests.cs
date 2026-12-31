using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Infrastructure.Tests.CodePolicies.Infrastructure;

public static class AppDomainExtensionsTests
{
   public static class AllLibraryTypesOfThisRepository
   {
      [XF]
      public static void ReturnsTypesFromEveryLibraryOfThisRepository()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllLibraryTypesOfThisRepository();
         var libraries = AppDomain.CurrentDomain.AllLibraryAssembliesOfThisRepository();

         libraries.Must().NotBeEmpty();

         var librariesWithTypes = allTypes
                                 .GroupBy(type => type.Assembly)
                                 .Select(group => group.Key)
                                 .ToList();

         var librariesWithoutTypes = libraries
                                    .Where(assembly => !librariesWithTypes.Contains(assembly))
                                    .ToList();

         librariesWithoutTypes.Must().BeEmpty();
      }

      [XF]
      public static void ReturnsBothPublicAndInternalTypes()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllLibraryTypesOfThisRepository();

         var publicTypes = allTypes.Where(type => type.IsPublic || type.IsNestedPublic).ToList();
         var internalTypes = allTypes.Where(type => type is { IsPublic: false, IsNestedPublic: false, IsNestedPrivate: false, IsNestedFamily: false, IsNestedFamORAssem: false, IsNestedFamANDAssem: false }).ToList();

         publicTypes.Must().NotBeEmpty();
         internalTypes.Must().NotBeEmpty();
      }

      [XF]
      public static void ReturnsClasses()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllLibraryTypesOfThisRepository();
         var classes = allTypes.Where(type => type.IsClass).ToList();

         classes.Must().NotBeEmpty();
      }

      [XF]
      public static void ReturnsInterfaces()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllLibraryTypesOfThisRepository();
         var interfaces = allTypes.Where(type => type.IsInterface).ToList();

         interfaces.Must().NotBeEmpty();
      }

      [XF]
      public static void ReturnsStructs()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllLibraryTypesOfThisRepository();
         var structs = allTypes.Where(type => type is { IsValueType: true, IsEnum: false }).ToList();

         structs.Must().NotBeEmpty();
      }
   }
}

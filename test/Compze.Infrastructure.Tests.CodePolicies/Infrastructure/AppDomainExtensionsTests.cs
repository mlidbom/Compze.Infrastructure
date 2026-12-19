using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Infrastructure.Tests.CodePolicies.Infrastructure;

public static class AppDomainExtensionsTests
{
   public static class AllTypesOfThisRepository
   {
      [XF]
      public static void ReturnsTypesFromEveryAssemblyOfThisRepository()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllTypesOfThisRepository();
         var assembliesOfThisRepository = AppDomain.CurrentDomain.AllAssembliesOfThisRepository();

         assembliesOfThisRepository.Must().NotBeEmpty();

         var assembliesWithTypes = allTypes
                                  .GroupBy(type => type.Assembly)
                                  .Select(group => group.Key)
                                  .ToList();

         var assembliesWithoutTypes = assembliesOfThisRepository
                                     .Where(assembly => !assembliesWithTypes.Contains(assembly))
                                     .ToList();

         assembliesWithoutTypes.Must().BeEmpty();
      }

      [XF]
      public static void ReturnsBothPublicAndInternalTypes()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllTypesOfThisRepository();

         var publicTypes = allTypes.Where(type => type.IsPublic || type.IsNestedPublic).ToList();
         var internalTypes = allTypes.Where(type => type is { IsPublic: false, IsNestedPublic: false, IsNestedPrivate: false, IsNestedFamily: false, IsNestedFamORAssem: false, IsNestedFamANDAssem: false }).ToList();

         publicTypes.Must().NotBeEmpty();
         internalTypes.Must().NotBeEmpty();
      }

      [XF]
      public static void ReturnsClasses()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllTypesOfThisRepository();
         var classes = allTypes.Where(type => type.IsClass).ToList();

         classes.Must().NotBeEmpty();
      }

      [XF]
      public static void ReturnsInterfaces()
      {
         AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

         var allTypes = AppDomain.CurrentDomain.AllTypesOfThisRepository();
         var interfaces = allTypes.Where(type => type.IsInterface).ToList();

         interfaces.Must().NotBeEmpty();
      }
   }
}

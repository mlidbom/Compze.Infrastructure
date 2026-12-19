using System.Reflection;

namespace Compze.Infrastructure.Tests.CodePolicies.Infrastructure;

static class AppDomainExtensions
{
   extension(AppDomain @this)
   {
      ///<summary>Every loaded assembly of a project of <see cref="ThisRepository"/>, libraries and test projects alike: the set the<br/>
      /// code policies scan. <see cref="AssemblyScanCoveragePolicy"/> guards that this set covers every project of the solution.</summary>
      ///<remarks>Not every loaded assembly whose name starts with <c>Compze.</c>: the tests load Compze assemblies that come from<br/>
      /// packages, such as Compze.Must's, and those are policed in the repository that builds them.</remarks>
      public IReadOnlyList<Assembly> AllAssembliesOfThisRepository() =>
         [
            .. @this.GetAssemblies()
                    .Where(IsOfThisRepository)
         ];

      ///<summary>Every type in <see cref="AllAssembliesOfThisRepository"/>.</summary>
      public IReadOnlyList<Type> AllTypesOfThisRepository() =>
         [
            .. @this.AllAssembliesOfThisRepository()
                    .SelectMany(assembly => assembly.GetTypes())
         ];

      ///<summary>The loaded assemblies of this repository's libraries — the shipped packages the code policies govern.<br/>
      /// The test projects' assemblies are not among them.</summary>
      public IReadOnlyList<Assembly> AllLibraryAssembliesOfThisRepository() =>
         [
            .. @this.GetAssemblies()
                    .Where(IsALibraryOfThisRepository)
         ];

      ///<summary>Every type in <see cref="AllLibraryAssembliesOfThisRepository"/>.</summary>
      public IReadOnlyList<Type> AllLibraryTypesOfThisRepository() =>
         [
            .. @this.AllLibraryAssembliesOfThisRepository()
                    .SelectMany(assembly => assembly.GetTypes())
         ];
   }

   static bool IsOfThisRepository(Assembly assembly) => !assembly.IsDynamic && ThisRepository.HasProject(assembly.GetName().Name!);

   static bool IsALibraryOfThisRepository(Assembly assembly) => !assembly.IsDynamic && ThisRepository.IsLibraryProject(assembly.GetName().Name!);
}

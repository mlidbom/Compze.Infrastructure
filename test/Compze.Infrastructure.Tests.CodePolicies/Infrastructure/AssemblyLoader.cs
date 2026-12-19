using System.Reflection;

namespace Compze.Infrastructure.Tests.CodePolicies.Infrastructure;

///<summary>Loads the assemblies of this repository's projects from the test assembly's output folder, where this test project's<br/>
/// references to every other project of the solution put them. The code policies judge the loaded assemblies, and one that<br/>
/// nothing has loaded yet would be exempt from every policy.</summary>
static class AssemblyLoader
{
   ///<summary>Loads each assembly in the output folder that is a project of <see cref="ThisRepository"/> and isn't loaded yet.</summary>
   public static void EnsureTheAssembliesOfThisRepositoryAreLoaded()
   {
      var outputFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
      var assemblyPathsOfThisRepository = Directory.GetFiles(outputFolder, "*.dll", SearchOption.TopDirectoryOnly)
                                                   .Where(assemblyPath => ThisRepository.HasProject(Path.GetFileNameWithoutExtension(assemblyPath)));

      foreach(var assemblyPath in assemblyPathsOfThisRepository)
      {
         var assemblyName = AssemblyName.GetAssemblyName(assemblyPath);
         if(AppDomain.CurrentDomain.GetAssemblies().All(loadedAssembly => loadedAssembly.FullName != assemblyName.FullName))
         {
            Assembly.LoadFrom(assemblyPath);
         }
      }
   }
}

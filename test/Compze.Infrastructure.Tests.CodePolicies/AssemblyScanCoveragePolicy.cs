using Compze.Infrastructure.Tests.CodePolicies.Infrastructure;
using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Infrastructure.Tests.CodePolicies;

///<summary>Guards the code policies' blind spot: every policy in this project inspects the assemblies of this repository loaded beside<br/>
/// the test assembly, and an assembly that is not loaded is silently exempt from every policy. This guard makes the loaded set<br/>
/// provably cover every project of the solution.</summary>
///<remarks>Test projects are policed too, not only the libraries: <see cref="PrivateNamespaceIsolationPolicy"/> forbids them to reach into<br/>
/// a <c>_private</c> namespace, <see cref="NamespaceVisibilityPolicy"/> forbids them a <c>Public</c> section, and<br/>
/// <see cref="TestProjectInternalsVisibleToPolicy"/> judges the grants each assembly makes. A failure's fix is always the same: add the named<br/>
/// project as a project reference of <c>Compze.Infrastructure.Tests.CodePolicies</c>.</remarks>
public static class AssemblyScanCoveragePolicy
{
   [XF] public static void Every_projects_assembly_is_loaded_for_scanning()
   {
      AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();
      var loadedAssemblyNames = AppDomain.CurrentDomain.AllAssembliesOfThisRepository().Select(it => it.GetName().Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);

      var violations = ThisRepository.ProjectNames
                                     .Where(projectName => !loadedAssemblyNames.Contains(projectName))
                                     .Select(projectName => $"{projectName} is not loaded for scanning")
                                     .Order(StringComparer.Ordinal)
                                     .ToList();

      violations.Must().SequenceEqual(Array.Empty<string>());
   }
}

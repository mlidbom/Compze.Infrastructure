using System.Reflection;
using System.Runtime.CompilerServices;
using Compze.Infrastructure.Tests.CodePolicies.Infrastructure;
using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Infrastructure.Tests.CodePolicies;

///<summary>Enforces the white-box-isolation half of the black-box-testing strategy
/// (the airule <c>Fprojs/Compze.Infrastructure/03-compze-library-design/005-only-black-box-tests</c>): specifications that reach into internal
/// code live only in test projects dedicated to that, the white-box test projects of <see cref="ThisRepository.IsWhiteBoxTestProject"/>,
/// such as the <c>*.InternalSpecifications</c> family. Every other test project tests the public API exclusively, so it must receive
/// ZERO <see cref="InternalsVisibleToAttribute"/> grants.</summary>
///<remarks>Checked at the grant, not the usage: an InternalsVisibleTo grant to an ordinary test project is a standing invitation
/// to write white-box tests there, so it is a violation even while unused.</remarks>
public static class TestProjectInternalsVisibleToPolicy
{
   [XF] public static void Only_white_box_test_projects_receive_InternalsVisibleTo_grants()
   {
      AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

      var violations = AppDomain.CurrentDomain.AllAssembliesOfThisRepository()
                                .SelectMany(assembly => assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
                                                                .Select(grant => grant.AssemblyName.Split(',')[0].Trim())
                                                                .Where(consumer => ThisRepository.IsTestProject(consumer) && !ThisRepository.IsWhiteBoxTestProject(consumer))
                                                                .Select(consumer => $"{assembly.GetName().Name} grants InternalsVisibleTo the ordinary test project {consumer}"))
                                .Distinct()
                                .Order(StringComparer.Ordinal)
                                .ToList();

      violations.Must().SequenceEqual(Array.Empty<string>());
   }
}

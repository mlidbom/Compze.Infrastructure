using System.Xml.Linq;
using Compze.Internals.Contracts;
using static Compze.Internals.Contracts.Contract;

namespace Compze.Infrastructure.Tests.CodePolicies.Infrastructure;

///<summary>The repository the running tests were built from: which projects it contains, and whether each is a library or a test
/// project — the facts the code policies judge the compiled assemblies against.</summary>
///<remarks>Every one of those facts is read from <c>Compze.Infrastructure.slnx</c>, never from the directories around the test
/// assembly. The distinction matters because the tests do not always run where the repository is. NCrunch builds and runs each
/// project in a workspace holding compiled output and a short list of copied files, and it may ship that workspace to a grid node
/// on another machine entirely, where no path into the developer's working tree exists at all. A policy that answered "is this a
/// test project?" by probing for its <c>.csproj</c> would answer no to every project there — and then pass, having examined
/// nothing. The solution file is one file, it already names every project and whether it sits under <c>src</c> or <c>test</c>, and
/// the project's <c>.ncrunchproject</c> already copies it into the workspace, so it travels wherever the tests do.</remarks>
static class ThisRepository
{
   const string SolutionFileName = "Compze.Infrastructure.slnx";

   ///<summary>Every project in the solution, by its name, with its path as the solution spells it, such as
   /// <c>src/Compze.UnitOfWork/Compze.UnitOfWork.csproj</c>. A project's name is the name of its project file, and of its assembly.</summary>
   static readonly IReadOnlyDictionary<string, string> ProjectPathsByName = ReadProjectPathsFromSolution();

   ///<summary>The names of every project in the solution, libraries and test projects alike.</summary>
   public static IEnumerable<string> ProjectNames => ProjectPathsByName.Keys;

   ///<summary>The names of every project the solution places under <c>src/</c>: the shipped libraries.</summary>
   public static IEnumerable<string> LibraryProjectNames => ProjectNames.Where(IsLibraryProject);

   ///<summary>True when <paramref name="projectName"/> is any project of the solution, a library or a test project.</summary>
   public static bool HasProject(string projectName) => ProjectPathsByName.ContainsKey(projectName);

   ///<summary>True when <paramref name="projectName"/> is a library: the solution places it under <c>src/</c>.</summary>
   public static bool IsLibraryProject(string projectName) => IsUnder("src", projectName);

   ///<summary>True when <paramref name="projectName"/> is a test project: the solution places it under <c>test/</c>.</summary>
   public static bool IsTestProject(string projectName) => IsUnder("test", projectName);

   ///<summary>True when <paramref name="projectName"/> is a test project that declares itself white-box — the <c>*.InternalSpecifications</c>
   /// and <c>*.Internals</c> families, the only test projects allowed to reach past a library's public API.</summary>
   ///<remarks>Matched on the name's ending, not on containing <c>Internals</c> anywhere: a package such as Compze's
   /// <c>Compze.Internals.*</c> puts that word in the middle of the names of its perfectly ordinary black-box specification projects.</remarks>
   public static bool IsWhiteBoxTestProject(string projectName) =>
      IsTestProject(projectName)
   && (projectName.EndsWith("InternalSpecifications", StringComparison.Ordinal) || projectName.EndsWith(".Internals", StringComparison.Ordinal));

   static bool IsUnder(string folder, string projectName) =>
      ProjectPathsByName.TryGetValue(projectName, out var projectPath) && projectPath.StartsWith($"{folder}/", StringComparison.OrdinalIgnoreCase);

   static IReadOnlyDictionary<string, string> ReadProjectPathsFromSolution()
   {
      var solutionPath = Path.Combine(FindRoot(), SolutionFileName);
      var projectPathsByName = XDocument.Load(solutionPath)
                                        .Descendants("Project")
                                        .Select(project => project.Attribute("Path")!.Value.Replace('\\', '/'))
                                        .ToDictionary(projectPath => Path.GetFileNameWithoutExtension(projectPath), StringComparer.OrdinalIgnoreCase);

      State.Assert(projectPathsByName.Count > 0, () => $"{solutionPath} declares no projects, so every policy that asks what a project is would answer no and pass having examined nothing.");
      return projectPathsByName;
   }

   ///<summary>The directory holding <see cref="SolutionFileName"/>. In a normal run this is the repository root; in an NCrunch
   /// workspace it is the workspace, which holds the copied solution file.</summary>
   static string FindRoot()
   {
      var directory = new DirectoryInfo(AppContext.BaseDirectory);
      while(directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
         directory = directory.Parent;

      State.Assert(directory is not null, () => $"Found no {SolutionFileName} above {AppContext.BaseDirectory}. A test runner that copies the assembly out of the repository must copy the solution file with it - see this project's .ncrunchproject.");
      return directory.FullName;
   }
}

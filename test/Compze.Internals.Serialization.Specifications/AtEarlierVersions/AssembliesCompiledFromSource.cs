using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Compze.Internals.Serialization.Specifications.AtEarlierVersions;

///<summary>Assemblies compiled from C# source as a specification runs, for types in an assembly of their own: one that declares a serialized<br/>
/// data version of its own, or none. Each can reference those compiled before it, and every assembly the specifications reference.</summary>
sealed class AssembliesCompiledFromSource : AssemblyLoadContext
{
   static readonly IReadOnlyList<MetadataReference> TheSpecificationsReferences =
      [..((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(it => MetadataReference.CreateFromFile(it))];

   readonly Dictionary<string, Assembly> _compiled = [];
   readonly List<MetadataReference> _references = [..TheSpecificationsReferences];

   ///<summary>The assembly named <paramref name="assemblyName"/> that <paramref name="source"/> compiles to.</summary>
   internal Assembly Compile(string assemblyName, string source)
   {
      var compilation = CSharpCompilation.Create(assemblyName,
                                                 [CSharpSyntaxTree.ParseText(source)],
                                                 _references,
                                                 new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
      using var image = new MemoryStream();
      var emitted = compilation.Emit(image);
      if(!emitted.Success)
         throw new InvalidOperationException($"{assemblyName} doesn't compile:{Environment.NewLine}{string.Join(Environment.NewLine, emitted.Diagnostics)}");

      image.Position = 0;
      var assembly = LoadFromStream(image);
      _compiled.Add(assemblyName, assembly);
      _references.Add(MetadataReference.CreateFromImage(image.ToArray()));
      return assembly;
   }

   ///<summary>An assembly compiled here, by its name, or null for the default context to load it.</summary>
   protected override Assembly? Load(AssemblyName assemblyName) => _compiled.GetValueOrDefault(assemblyName.Name!);
}

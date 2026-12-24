using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Compze.Infrastructure.Tests.Compilation;

///<summary>A consumer of this repository's packages: compiles code that uses them as a consuming project does, with nullable reference<br/>
/// types enabled, against every assembly that the specifications reference.</summary>
///<remarks>A library's signatures decide which of a consumer's calls compile, and which compile without warnings. Compiling consumer<br/>
/// code is how a specification observes that: what the library does at run time doesn't show it.</remarks>
public sealed class LibraryConsumer
{
   static readonly CSharpCompilation CompilationWithoutCode =
      CSharpCompilation.Create("Consumer",
                               references: ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(it => MetadataReference.CreateFromFile(it)),
                               options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

   readonly string _declarations;

   ///<param name="declarations">What starts the consumer's file: its using directives, and any types that its code uses.</param>
   public LibraryConsumer(string declarations) => _declarations = declarations;

   ///<summary>Compiles <paramref name="members"/> as the members of a static class.</summary>
   public ConsumerCode Compile(string members)
   {
      var source = $$"""
                     {{_declarations}}

                     static class Consumer
                     {
                        {{members}}
                     }
                     """;

      return new ConsumerCode([..CompilationWithoutCode.AddSyntaxTrees(CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest)))
                                                       .GetDiagnostics()
                                                       .Where(it => it.Severity >= DiagnosticSeverity.Warning)]);
   }
}

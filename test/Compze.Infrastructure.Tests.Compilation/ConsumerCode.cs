using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Compze.Infrastructure.Tests.Compilation;

///<summary>Code that a <see cref="LibraryConsumer"/> has compiled, and what the compiler said about it.</summary>
public sealed class ConsumerCode
{
   readonly IReadOnlyList<Diagnostic> _warningsAndErrors;

   internal ConsumerCode(IReadOnlyList<Diagnostic> warningsAndErrors) => _warningsAndErrors = warningsAndErrors;

   ///<summary>The warnings and errors that compiling the code gave, each with its severity, id and message, such as<br/>
   /// <c>Error CS0103: The name 'account' does not exist in the current context</c>.</summary>
   public IReadOnlyList<string> WarningsAndErrors => [.._warningsAndErrors.Select(it => $"{it.Severity} {it.Id}: {it.GetMessage(CultureInfo.InvariantCulture)}")];
}

using System.Runtime.CompilerServices;
using Compze.xUnitMatrix;

// ReSharper disable ExplicitCallerInfoArgument The attribute passes on the file and line it was applied at, which MatrixTheoryAttribute reports the theory at.

namespace Compze.Sql.InternalSpecifications.TestInfrastructure;

///<summary>Runs a fact once for each combination that the combinations file lists: the sql layer it runs on, and the dependency injection<br/>
/// container the sql layer is registered in.</summary>
///<remarks>The file is <c>TestUsingSqlLayersAndContainers</c>, beside this project's file, whose lines are <c>SqlLayer:Container</c>, such as<br/>
/// <c>MySql:Microsoft</c>. Git ignores it, so that each checkout chooses its own; the first build makes it from<br/>
/// <c>TestUsingSqlLayersAndContainers.example</c>, which lists every combination, and copies it to the output folder, where it is read.</remarks>
sealed class EachSqlLayerTheoryAttribute(
   [CallerFilePath] string? sourceFilePath = null,
   [CallerLineNumber] int sourceLineNumber = -1)
   : MatrixTheoryAttribute<SqlLayer, Container>(
      configurationFileName: "TestUsingSqlLayersAndContainers",
      sourceFilePath: sourceFilePath,
      sourceLineNumber: sourceLineNumber)
{
   ///<summary>The sql layer of the combination the running fact runs on.</summary>
   internal static SqlLayer SqlLayer => CurrentDimensionValue1;

   ///<summary>The dependency injection container of the combination the running fact runs on.</summary>
   internal static Container Container => CurrentDimensionValue2;
}

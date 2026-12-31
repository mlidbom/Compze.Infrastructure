using System.Runtime.CompilerServices;
using Compze.Must;
using Compze.Infrastructure.Tests.CodePolicies.Infrastructure;
using Compze.xUnitBDD;

namespace Compze.Infrastructure.Tests.CodePolicies;

///<summary>Enforces the part of the airule <c>Code policies/highlight-public-vs-internal-parts-of-projects</c> that<br/>
/// Compze.CodePolicies.Analyzers can't: an <c>_internal</c> namespace holds only types that another <em>library</em> uses, through<br/>
/// <see cref="InternalsVisibleToAttribute"/>. A type that no other library uses belongs in a <c>_private</c> namespace.</summary>
///<remarks>An analyzer sees one project at a time, and this takes all of them. The analyzers enforce the rest of the airule in every<br/>
/// project of this repository, among it the converse: a type that another assembly uses can't be in a <c>_private</c> namespace.</remarks>
public static class InternalNamespaceSharingPolicy
{
   ///<remarks>Test projects, those that test internals among them, aren't counted as users. That a specification uses a type says nothing of<br/>
   /// whether shipped code depends on it: counting it would let a type be in <c>_internal</c> on the strength of a test alone.</remarks>
   [XF] public static void Every_type_in_an__internal_namespace_is_referenced_by_another_library()
   {
      AssemblyLoader.EnsureTheAssembliesOfThisRepositoryAreLoaded();

      var typesReferencedByAnotherLibrary = AppDomain.CurrentDomain.AllLibraryAssembliesOfThisRepository()
                                                     .SelectMany(library => library.GetReferencedTopLevelTypes())
                                                     .ToHashSet();

      var violations = AppDomain.CurrentDomain.AllLibraryTypesOfThisRepository()
                                .Where(type => IsHandwrittenTopLevelType(type) && IsInInternalNamespace(type) && !IsReferencedByAnotherLibrary(type))
                                .Select(type => type.FullName!)
                                .Order(StringComparer.Ordinal)
                                .ToList();

      violations.Must().SequenceEqual(Array.Empty<string>());

      bool IsReferencedByAnotherLibrary(Type type) => typesReferencedByAnotherLibrary.Contains((type.Assembly.GetName().Name!, type.Namespace!, type.Name));
   }

   static bool IsHandwrittenTopLevelType(Type type) => !type.IsNested && !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);

   static bool IsInInternalNamespace(Type type) => type.Namespace?.Split('.').Contains("_internal") == true;
}

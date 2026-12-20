using System.Reflection;
using Compze.Contracts;
using Compze.SerializedData;
using static Compze.Contracts.Contract;

namespace Compze.Internals.Serialization._private;

///<summary>The renames declared of a member of a type with <see cref="RenamedFromAttribute"/>: on the member itself, and on each property<br/>
/// of an interface that it implements, so that a renamed property of a tevent interface is declared once, on the interface.</summary>
///<remarks>A member's renames are declared in one assembly, so that their versions are versions of one assembly's serialized data.</remarks>
sealed class DeclaredRenames
{
   readonly IReadOnlyList<DeclaredChange> _renames;

   DeclaredRenames(IReadOnlyList<DeclaredChange> renames) => _renames = renames;

   ///<summary>The renames declared of <paramref name="member"/>, a member of <paramref name="type"/>, whose renamed interface properties<br/>
   /// are <paramref name="renamedInterfaceProperties"/>, or null when none is.</summary>
   internal static DeclaredRenames? Of(Type type, MemberInfo member, RenamedInterfaceProperties renamedInterfaceProperties)
   {
      var renames = new[] { member }.Concat(renamedInterfaceProperties.ImplementedBy(member))
                                    .SelectMany(declaredOn => declaredOn.GetCustomAttributes<RenamedFromAttribute>(inherit: false)
                                                                        .Select(it => DeclaredChange.RenameOf(declaredOn, it)))
                                    .Distinct()
                                    .OrderBy(it => it.Version)
                                    .ToList();
      if(renames.Count == 0) return null;

      State.Assert(renames.Select(it => it.Assembly).Distinct().Count() == 1,
                   () => $"{type.FullName}.{member.Name} is declared renamed in more than one assembly: {string.Join(", ", renames.Select(it => it.Declaration))}. "
                       + "Declare each rename once, where the member is declared: on the interface's property, for a property that a class implements.");
      var renamedTwiceInOneVersion = renames.GroupBy(it => it.Version).FirstOrDefault(it => it.Count() > 1);
      State.Assert(renamedTwiceInOneVersion == null,
                   () => $"{type.FullName}.{member.Name} is declared renamed more than once in version {renamedTwiceInOneVersion!.Key}: "
                       + $"{string.Join(", ", renamedTwiceInOneVersion.Select(it => it.Declaration))}. Keep the one it was renamed from.");

      return new DeclaredRenames(renames);
   }

   ///<summary>The renames, in the order of their versions.</summary>
   internal IReadOnlyList<DeclaredChange> Renames => _renames;

   ///<summary>The name the member was serialized as at <paramref name="versions"/>: of the renames made in a later version, the one made<br/>
   /// first gives it, or null where none was, and the member has its current name.</summary>
   internal string? PreviousNameAt(SerializedDataVersions versions) => _renames.FirstOrDefault(it => it.AppliesAt(versions))?.Name;
}

using System.Reflection;
using Compze.Internals.Contracts;
using Compze.SerializedData;
using static Compze.Internals.Contracts.Contract;

namespace Compze.Internals.Serialization._private;

///<summary>The renames declared of a member of a type with <see cref="RenamedFromAttribute"/>: on the member itself, and on each property<br/>
/// of an interface that it implements, so that a renamed property of a tevent interface is declared once, on the interface.</summary>
///<remarks>A member's renames are declared in one assembly, so that their versions are versions of one assembly's serialized data.</remarks>
sealed class DeclaredRenames
{
   ///<summary>The renamed member, as messages name it: <c>Orders.Receipt.Accepted</c>.</summary>
   readonly string _renamedMember;

   DeclaredRenames(string renamedMember, IReadOnlyList<DeclaredChange> renames)
   {
      _renamedMember = renamedMember;
      Renames = renames;
      AssertDeclaredInOneAssembly();
      AssertRenamedAtMostOnceInEachVersion();
   }

   ///<summary>The renames declared of <paramref name="member"/>, a member of <paramref name="type"/>, whose renamed interface properties<br/>
   /// are <paramref name="renamedInterfaceProperties"/>, or null when none is.</summary>
   internal static DeclaredRenames? Of(Type type, MemberInfo member, RenamedInterfaceProperties renamedInterfaceProperties)
   {
      var renames = RenamesDeclaredOn([member, ..renamedInterfaceProperties.ImplementedBy(member)]);
      return renames.Count == 0 ? null : new DeclaredRenames($"{type.FullName}.{member.Name}", renames);
   }

   ///<summary>The renames, in the order of their versions.</summary>
   internal IReadOnlyList<DeclaredChange> Renames { get; }

   ///<summary>The name the member was serialized as at <paramref name="versions"/>: of the renames made in a later version, the one made<br/>
   /// first gives it, or null where none was, and the member has its current name.</summary>
   internal string? PreviousNameAt(SerializedDataVersions versions) => Renames.FirstOrDefault(it => it.AppliesAt(versions))?.Name;

   void AssertDeclaredInOneAssembly() =>
      State.Assert(Renames.Select(it => it.Assembly).Distinct().Count() == 1,
                   $"{_renamedMember} is declared renamed in more than one assembly: {string.Join(", ", Renames.Select(it => it.Declaration))}. "
                 + $"Declare each rename once, where the member is declared: on the interface's property, for a property that a class implements.");

   void AssertRenamedAtMostOnceInEachVersion()
   {
      var renamedTwiceInOneVersion = Renames.GroupBy(it => it.Version).FirstOrDefault(it => it.Count() > 1);
      State.Assert(renamedTwiceInOneVersion == null,
                   $"{_renamedMember} is declared renamed more than once in version {renamedTwiceInOneVersion!.Key}: "
                 + $"{string.Join(", ", renamedTwiceInOneVersion.Select(it => it.Declaration))}. Keep the one it was renamed from.");
   }

   ///<summary>The renames declared on <paramref name="members"/>, each once, in the order of their versions.</summary>
   static IReadOnlyList<DeclaredChange> RenamesDeclaredOn(IEnumerable<MemberInfo> members) =>
      [..members.SelectMany(declaredOn => declaredOn.GetCustomAttributes<RenamedFromAttribute>(inherit: false)
                                                    .Select(it => DeclaredChange.RenameOf(declaredOn, it)))
                .Distinct()
                .OrderBy(it => it.Version)];
}

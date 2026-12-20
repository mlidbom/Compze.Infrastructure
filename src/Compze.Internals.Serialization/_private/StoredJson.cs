namespace Compze.Internals.Serialization._private;

sealed class StoredJson : IStoredJson
{
   readonly LossesOfAReadBack _losses;
   readonly MembersOfStoredJson _members;

   internal StoredJson(TypesInStoredJson types, Func<Type, bool> isNoneType)
   {
      _losses = new LossesOfAReadBack(types);
      _members = new MembersOfStoredJson(types, isNoneType);
   }

   public IReadOnlyList<string> DescribeLosses(Type type, string stored, string rewritten) => _losses.DescribeLosses(type, stored, rewritten);

   public IReadOnlyList<StoredMember> GetStoredMembers(Type type, string json) => _members.GetStoredMembers(type, json);
}

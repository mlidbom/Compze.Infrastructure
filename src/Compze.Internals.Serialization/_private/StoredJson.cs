namespace Compze.Internals.Serialization._private;

sealed class StoredJson(TypesInStoredJson types) : IStoredJson
{
   readonly LossesOfAReadBack _losses = new(types);

   public IReadOnlyList<string> DescribeLosses(Type type, string stored, string rewritten) => _losses.DescribeLosses(type, stored, rewritten);
}

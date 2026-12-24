namespace Compze.Serialization.Testing._private;

///<summary>What a sample is known as: a type id, or a name that outlives renaming the class.</summary>
static class StoredIdentity
{
   ///<summary>Whether <paramref name="storedAs"/> is shaped as a type id, which names an assembly after a comma, rather than as a name.</summary>
   ///<remarks>The type map can't be asked instead: it throws for text that isn't shaped as a type id, so that corrupt stored data is noticed.</remarks>
   internal static bool IsTypeId(string storedAs) => storedAs.Contains(',', StringComparison.Ordinal);
}

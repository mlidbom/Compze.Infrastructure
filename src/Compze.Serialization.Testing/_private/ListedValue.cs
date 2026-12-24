namespace Compze.Serialization.Testing._private;

///<summary>A value the specification listed, as a sample not yet stored.</summary>
sealed class ListedValue(Type storedClass, string fileName, Sample sample)
{
   ///<summary>The class it counts as a value of.</summary>
   internal Type StoredClass { get; } = storedClass;

   ///<summary>What its sample's file is called, which is only for reading it: the name it is stored by, or its class's.</summary>
   internal string FileName { get; } = fileName;

   internal Sample Sample { get; } = sample;

   public override string ToString() => $"the value {(StoredIdentity.IsTypeId(Sample.StoredAs) ? $"written as a {Sample.WrittenAs}" : $"stored as {Sample.StoredAs}")}";
}

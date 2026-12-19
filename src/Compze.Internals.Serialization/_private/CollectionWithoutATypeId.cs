using System.Text.Json;

namespace Compze.Internals.Serialization._private;

///<summary>Which collections a member declared as a BCL collection interface can hold without a <c>$type</c>, and what they read back as.</summary>
sealed class CollectionWithoutATypeId
{
   internal static CollectionWithoutATypeId? For(Type declaredType) =>
      CollectionInterfaces.TheTypeReadBackAs(declaredType) is {} type ? new CollectionWithoutATypeId(type) : null;

   internal Type TypeReadBackAs { get; }
   readonly Type? _listItemType;

   ///<summary>A collection expression made for an <c>IReadOnlyList&lt;Novel&gt;</c> and held as an <c>IReadOnlyList&lt;Book&gt;</c> needs its<br/>
   /// <c>$type</c>. Without it each novel would read back as a book: only those of the declared item type are held without one.</summary>
   readonly CollectionExpressionLists.OfItemType? _collectionExpressionsOfTheDeclaredItemType;

   CollectionWithoutATypeId(Type typeReadBackAs)
   {
      TypeReadBackAs = typeReadBackAs;
      if(typeReadBackAs.GetGenericTypeDefinition() != typeof(List<>)) return;
      _listItemType = typeReadBackAs.GetGenericArguments()[0];
      _collectionExpressionsOfTheDeclaredItemType = new CollectionExpressionLists.OfItemType(_listItemType);
   }

   internal bool Includes(object value) => value.GetType() == TypeReadBackAs || _collectionExpressionsOfTheDeclaredItemType?.Include(value) == true;

   ///<summary>The compiler uses <see cref="Array.Empty{T}"/> for an empty collection expression targeting a read-only sequence interface.<br/>
   /// For bytes, System.Text.Json writes that array as the empty Base64 string. No other byte array is written without its type here.</summary>
   internal bool IsTheEmptyByteArray(in Utf8JsonReader reader) =>
      _listItemType == typeof(byte) && reader.TokenType == JsonTokenType.String && reader.ValueTextEquals("");
}

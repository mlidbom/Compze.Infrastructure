namespace Compze.Internals.Serialization._internal;

///<summary>A member of a type where stored JSON holds it: the type it is a member of and its name, which a value is stored under wherever<br/>
/// the type sits, the path it sits at in that JSON, and whether it holds a value there.</summary>
///<remarks>A member renamed since the JSON was stored has its current name, and the path holds the names it was stored under, so its<br/>
/// name need not be the path's last part.</remarks>
///<remarks>A member holds no value when it holds null, an absence of a value, such as Compze's <c>Option&lt;T&gt;.None</c>, or a collection<br/>
/// with no items, whose items' members nothing then guards.</remarks>
sealed class StoredMember
{
   internal StoredMember(Type type, Type declaringType, string name, string path, bool hasValue)
   {
      Type = type;
      DeclaringType = declaringType;
      Name = name;
      Path = path;
      HasValue = hasValue;
   }

   ///<summary>The type it is a member of.</summary>
   internal Type Type { get; }

   ///<summary>The type that declares it: <see cref="Type"/>, or a class that inherits from.</summary>
   internal Type DeclaringType { get; }

   ///<summary>The name the build stores it under: its current name, also where the JSON holds it under a name it had before a rename.</summary>
   internal string Name { get; }

   ///<summary>Where it sits in the JSON, by the names the JSON holds, such as <c>Lines[].Product</c>.</summary>
   internal string Path { get; }

   ///<summary>Whether it holds a value where it sits.</summary>
   internal bool HasValue { get; }

   ///<summary>The member of the type, wherever the type sits: <c>Namespace.Type.Member</c>.</summary>
   internal string FullName => $"{Type.FullName}.{Name}";
}

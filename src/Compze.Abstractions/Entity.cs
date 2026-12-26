using System.Diagnostics;
using Compze.Internals.Contracts;

namespace Compze.Abstractions;

///<summary>Base class for an <see cref="IEntity"/>: an object whose identity is its <see cref="Id"/>, which it retains through every change, and<br/>
/// through any number of persist and load cycles.<br/>
/// Two entities are equal when <see cref="object.GetType"/> returns the same type for both and their <see cref="Id"/>s are equal.</summary>
///<remarks>
/// Equal entities can have different state: an instance loaded earlier equals one loaded after the entity changed.<br/>
/// <br/>
/// <c>==</c> between two variables of an interface type, such as <see cref="IEntity"/>, compares references: C# doesn't let a class<br/>
/// change that. <see cref="Equals(object)"/>, sets and dictionaries compare by type and <see cref="Id"/> there too.<br/>
/// <br/>
/// An entity whose <see cref="Id"/> isn't set yet equals only itself, and has no hash code: <see cref="GetHashCode"/>, and comparing it<br/>
/// with another instance of its type, throw as reading its <see cref="Id"/> does.<br/>
/// <br/>
/// A subclass that needs another equality overrides <see cref="Equals(object)"/> and <see cref="GetHashCode"/>: <see cref="Equals(TEntity)"/>,<br/>
/// <c>==</c> and <c>!=</c> all call <see cref="Equals(object)"/>.
///</remarks>
[DebuggerDisplay("{GetType().Name} Id={Id}")]
public class Entity<TEntity> : IEntity, IEquatable<TEntity> where TEntity : Entity<TEntity>
{
   ///<summary>An entity whose <see cref="Id"/> is the <see cref="EntityId"/> of <paramref name="id"/>.</summary>
   protected Entity(Guid id) : this(new EntityId(id)) {}

   ///<summary>An entity whose <see cref="Id"/> is <paramref name="id"/>.</summary>
   protected Entity(EntityId id) => _id = id;

   ///<summary>An entity with a new <see cref="Id"/>.</summary>
   protected Entity() : this(EntityId.New()) {}

   EntityId _id;

   /// <inheritdoc />
   public virtual EntityId Id
   {
      get => _id._assert().NotNull();
      [Obsolete(ObsoleteMessage.ForInternalUseOnly)]
      protected set => _id = Argument.NotNull(value).__(value);
   }

   ///<summary>True if <paramref name="obj"/> is this instance, or an entity of the same actual type with an equal <see cref="Id"/>.</summary>
   public override bool Equals(object? obj) => ReferenceEquals(this, obj) || obj is Entity<TEntity> other && other.GetType() == GetType() && other.Id == Id;

   ///<summary>Returns what <see cref="Equals(object)"/> returns.</summary>
   public bool Equals(TEntity? other) => Equals((object?)other);

   ///<summary>The hash code of the <see cref="Id"/>.</summary>
   public override int GetHashCode() => Id.GetHashCode();

   ///<summary>True if both are null, or <paramref name="left"/> equals <paramref name="right"/> according to <see cref="Equals(object)"/>.</summary>
   public static bool operator ==(Entity<TEntity>? left, Entity<TEntity>? right) => Equals(left, right);

   ///<summary>True if <c>==</c> is false.</summary>
   public static bool operator !=(Entity<TEntity>? left, Entity<TEntity>? right) => !Equals(left, right);

   ///<summary>Returns a string similar to: MyType:MyId</summary>
   public override string ToString() => $"{GetType().Name}:{Id}";
}

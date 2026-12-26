namespace Compze.Abstractions.Specifications.EntityEquality;

sealed class PersonEqualByName : Entity<PersonEqualByName>
{
   readonly string _name;

   public PersonEqualByName(EntityId id, string name) : base(id) => _name = name;

   public override bool Equals(object? obj) => obj is PersonEqualByName other && other._name == _name;
   public override int GetHashCode() => _name.GetHashCode(StringComparison.Ordinal);
}

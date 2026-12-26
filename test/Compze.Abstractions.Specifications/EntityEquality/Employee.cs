namespace Compze.Abstractions.Specifications.EntityEquality;

sealed class Employee : Person
{
   public Employee(EntityId id, string name) : base(id, name) {}
}

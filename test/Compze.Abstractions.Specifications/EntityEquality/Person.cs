namespace Compze.Abstractions.Specifications.EntityEquality;

class Person : Entity<Person>
{
   public Person(EntityId id, string name) : base(id) => Name = name;

   public string Name { get; }
}

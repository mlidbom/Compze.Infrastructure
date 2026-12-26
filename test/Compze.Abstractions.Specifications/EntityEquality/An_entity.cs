using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Abstractions.Specifications.EntityEquality;

public class An_entity
{
   static readonly EntityId Id = EntityId.New();

   readonly Person _person = new(Id, "Anna");

   public class and_the_same_instance : An_entity
   {
      readonly Person _sameInstance;
      public and_the_same_instance() => _sameInstance = _person;

      [XF] public void IEquatable_equals_returns_true() => _person.Equals(_sameInstance).Must().BeTrue();
      [XF] public void Object_equals_returns_true() => Equals(_person, _sameInstance).Must().BeTrue();
      [XF] public void equals_operator_returns_true() => (_person == _sameInstance).Must().BeTrue();
      [XF] public void not_equals_operator_returns_false() => (_person != _sameInstance).Must().BeFalse();
   }

   public class and_another_instance_of_its_type_with_the_same_id_and_different_state : An_entity
   {
      readonly Person _sameId = new(new EntityId(Id.Value), "Anna Andersson");

      [XF] public void IEquatable_equals_returns_true() => _person.Equals(_sameId).Must().BeTrue();
      [XF] public void Object_equals_returns_true() => Equals(_person, _sameId).Must().BeTrue();
      [XF] public void equals_operator_returns_true() => (_person == _sameId).Must().BeTrue();
      [XF] public void not_equals_operator_returns_false() => (_person != _sameId).Must().BeFalse();
      [XF] public void their_hash_codes_are_equal() => _person.GetHashCode().Must().Be(_sameId.GetHashCode());
      [XF] public void a_set_that_contains_one_contains_the_other() => new HashSet<Person> { _person }.Contains(_sameId).Must().BeTrue();
   }

   public class and_another_instance_of_its_type_with_another_id_and_the_same_state : An_entity
   {
      readonly Person _anotherId = new(EntityId.New(), "Anna");

      [XF] public void IEquatable_equals_returns_false() => _person.Equals(_anotherId).Must().BeFalse();
      [XF] public void Object_equals_returns_false() => Equals(_person, _anotherId).Must().BeFalse();
      [XF] public void equals_operator_returns_false() => (_person == _anotherId).Must().BeFalse();
      [XF] public void not_equals_operator_returns_true() => (_person != _anotherId).Must().BeTrue();
   }

   public class and_an_instance_of_a_subclass_with_the_same_id : An_entity
   {
      readonly Employee _employee = new(Id, "Anna");

      [XF] public void IEquatable_equals_returns_false_in_both_directions()
      {
         _person.Equals(_employee).Must().BeFalse();
         _employee.Equals(_person).Must().BeFalse();
      }

      [XF] public void Object_equals_returns_false_in_both_directions()
      {
         Equals(_person, _employee).Must().BeFalse();
         Equals(_employee, _person).Must().BeFalse();
      }

      [XF] public void equals_operator_returns_false_in_both_directions()
      {
         (_person == _employee).Must().BeFalse();
         (_employee == _person).Must().BeFalse();
      }

      [XF] public void not_equals_operator_returns_true_in_both_directions()
      {
         (_person != _employee).Must().BeTrue();
         (_employee != _person).Must().BeTrue();
      }
   }

   public class and_an_entity_of_an_unrelated_type_with_the_same_id : An_entity
   {
      readonly IEntity _company = new Company(Id);

      [XF] public void Object_equals_returns_false() => Equals(_person, _company).Must().BeFalse();
   }

   public class and_null : An_entity
   {
      readonly Person? _null = null;

      [XF] public void IEquatable_equals_returns_false() => _person.Equals(_null).Must().BeFalse();
      [XF] public void Object_equals_returns_false() => Equals(_person, _null).Must().BeFalse();

      [XF] public void equals_operator_returns_false_in_both_directions()
      {
         (_person == _null).Must().BeFalse();
         (_null == _person).Must().BeFalse();
      }

      [XF] public void not_equals_operator_returns_true_in_both_directions()
      {
         (_person != _null).Must().BeTrue();
         (_null != _person).Must().BeTrue();
      }
   }
}

using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Abstractions.Specifications.EntityEquality;

public class An_entity_of_a_class_that_overrides_Equals
{
   static readonly EntityId Id = EntityId.New();

   readonly PersonEqualByName _person = new(Id, "Anna");

   public class and_an_instance_that_the_override_says_is_equal_though_its_id_differs : An_entity_of_a_class_that_overrides_Equals
   {
      readonly PersonEqualByName _sameName = new(EntityId.New(), "Anna");

      [XF] public void IEquatable_equals_returns_true() => _person.Equals(_sameName).Must().BeTrue();
      [XF] public void Object_equals_returns_true() => Equals(_person, _sameName).Must().BeTrue();
      [XF] public void equals_operator_returns_true() => (_person == _sameName).Must().BeTrue();
      [XF] public void not_equals_operator_returns_false() => (_person != _sameName).Must().BeFalse();
   }

   public class and_an_instance_that_the_override_says_is_not_equal_though_its_id_is_the_same : An_entity_of_a_class_that_overrides_Equals
   {
      readonly PersonEqualByName _anotherName = new(Id, "Bertil");

      [XF] public void IEquatable_equals_returns_false() => _person.Equals(_anotherName).Must().BeFalse();
      [XF] public void Object_equals_returns_false() => Equals(_person, _anotherName).Must().BeFalse();
      [XF] public void equals_operator_returns_false() => (_person == _anotherName).Must().BeFalse();
      [XF] public void not_equals_operator_returns_true() => (_person != _anotherName).Must().BeTrue();
   }
}

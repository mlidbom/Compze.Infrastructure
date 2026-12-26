using Compze.Must;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;
using AssertionFailedException = Compze.Internals.Contracts.Exceptions.AssertionFailedException;

namespace Compze.Abstractions.Specifications.EntityEquality;

public class An_entity_whose_id_is_not_set_yet
{
   readonly Person _personWithoutId = new(null!, "Anna");

   [XF] public void has_no_hash_code() => Invoking(() => _personWithoutId.GetHashCode()).Must().Throw<AssertionFailedException>();

   public class and_the_same_instance : An_entity_whose_id_is_not_set_yet
   {
      readonly Person _sameInstance;
      public and_the_same_instance() => _sameInstance = _personWithoutId;

      [XF] public void IEquatable_equals_returns_true() => _personWithoutId.Equals(_sameInstance).Must().BeTrue();
      [XF] public void Object_equals_returns_true() => Equals(_personWithoutId, _sameInstance).Must().BeTrue();
      [XF] public void equals_operator_returns_true() => (_personWithoutId == _sameInstance).Must().BeTrue();
      [XF] public void not_equals_operator_returns_false() => (_personWithoutId != _sameInstance).Must().BeFalse();
   }

   public class and_null : An_entity_whose_id_is_not_set_yet
   {
      readonly Person? _null = null;

      [XF] public void IEquatable_equals_returns_false() => _personWithoutId.Equals(_null).Must().BeFalse();
      [XF] public void Object_equals_returns_false() => Equals(_personWithoutId, _null).Must().BeFalse();
      [XF] public void equals_operator_returns_false() => (_personWithoutId == _null).Must().BeFalse();
      [XF] public void not_equals_operator_returns_true() => (_personWithoutId != _null).Must().BeTrue();
   }

   public class and_another_instance_of_its_type : An_entity_whose_id_is_not_set_yet
   {
      readonly Person _personWithId = new(EntityId.New(), "Anna");

      [XF] public void IEquatable_equals_throws_in_both_directions()
      {
         Invoking(() => _personWithoutId.Equals(_personWithId)).Must().Throw<AssertionFailedException>();
         Invoking(() => _personWithId.Equals(_personWithoutId)).Must().Throw<AssertionFailedException>();
      }

      [XF] public void Object_equals_throws_in_both_directions()
      {
         Invoking(() => Equals(_personWithoutId, _personWithId)).Must().Throw<AssertionFailedException>();
         Invoking(() => Equals(_personWithId, _personWithoutId)).Must().Throw<AssertionFailedException>();
      }

      [XF] public void equals_operator_throws_in_both_directions()
      {
         Invoking(() => _personWithoutId == _personWithId).Must().Throw<AssertionFailedException>();
         Invoking(() => _personWithId == _personWithoutId).Must().Throw<AssertionFailedException>();
      }

      [XF] public void not_equals_operator_throws_in_both_directions()
      {
         Invoking(() => _personWithoutId != _personWithId).Must().Throw<AssertionFailedException>();
         Invoking(() => _personWithId != _personWithoutId).Must().Throw<AssertionFailedException>();
      }
   }
}

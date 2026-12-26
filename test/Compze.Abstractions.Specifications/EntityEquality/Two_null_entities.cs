using Compze.Must;
using Compze.xUnitBDD;

namespace Compze.Abstractions.Specifications.EntityEquality;

public class Two_null_entities
{
   readonly Person? _null = null;
   readonly Person? _anotherNull = null;

   [XF] public void are_equal_by_the_equals_operator() => (_null == _anotherNull).Must().BeTrue();
   [XF] public void are_not_unequal_by_the_not_equals_operator() => (_null != _anotherNull).Must().BeFalse();
}

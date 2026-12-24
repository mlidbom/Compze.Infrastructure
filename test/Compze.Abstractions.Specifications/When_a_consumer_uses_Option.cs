using Compze.Infrastructure.Tests.Compilation;
using Compze.Must;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Abstractions.Specifications;

public class When_a_consumer_uses_Option
{
   [XF] public void a_value_becomes_Some_with_that_value()
   {
      Option<int> result = 42;
      result.Must().Satisfy(it => it is Option<int>.Some { Value: 42 });
   }

   [XF] public void an_object_converts_to_Some_holding_the_same_object()
   {
      object value = new();
      Option<object> result = value;
      result.Must().Satisfy(it => it is Option<object>.Some some && ReferenceEquals(some.Value, value));
   }

   [XF] public void Option_None_returns_the_same_None_for_the_same_value_type()
   {
      Option<int> first = Option.None;
      Option<int> second = Option.None;
      first.Must().Satisfy(it => it is Option<int>.None && ReferenceEquals(it, second));
   }

   [XF] public void Some_rejects_a_null_value() =>
      Invoking(() => new Option<string>.Some(null!)).Must().Throw<ArgumentNullException>();

   [XF] public void converting_a_null_string_rejects_the_null_value() =>
      Invoking(() => { Option<string> result = (string)null!; return result; }).Must().Throw<ArgumentNullException>();

   [XF] public void FromNullable_gives_None_for_a_null_reference() =>
      Option.FromNullable((string?)null).Must().Satisfy(it => it is Option<string>.None);

   [XF] public void FromNullable_gives_Some_holding_the_same_object_for_a_reference_that_is_not_null()
   {
      object value = new();
      Option.FromNullable(value).Must().Satisfy(it => it is Option<object>.Some some && ReferenceEquals(some.Value, value));
   }

   [XF] public void FromNullable_gives_None_for_a_nullable_value_without_a_value() =>
      Option.FromNullable((int?)null).Must().Satisfy(it => it is Option<int>.None);

   [XF] public void FromNullable_gives_Some_holding_the_value_of_a_nullable_value_with_a_value() =>
      Option.FromNullable((int?)42).Must().Satisfy(it => it is Option<int>.Some { Value: 42 });

   [Theory]
   [InlineData("static Option<Account> Lookup(Account account) => account;")]
   [InlineData("static Option<int> Lookup() => 42;")]
   [InlineData("static Option<IAccount> Lookup() => Option.None;")]
   [InlineData("static Option<IAccount> Lookup(IAccount account) => new Option<IAccount>.Some(account);")]
   [InlineData("static Option<object> Lookup(object account) => account;")]
   [InlineData("static Option<object> Lookup(object account) => new Option<object>.Some(account);")]
   [InlineData("static string Read(Option<string> answer) => answer switch { Option<string>.Some some => some.Value, Option<string>.None => string.Empty };")]
   [InlineData("static Option<string> Lookup(string? name) => Option.FromNullable(name);")]
   [InlineData("static Option<int> Lookup(int? number) => Option.FromNullable(number);")]
   [InlineData("static Option<IAccount> Lookup(IAccount? account) => Option.FromNullable(account);")]
   public void values_absence_and_exhaustive_switches_compile_without_diagnostics(string member) =>
      Consumer.Compile(member).WarningsAndErrors.Must().BeEmpty();

   [XF] public void an_interface_value_requires_explicit_Some_construction() =>
      Consumer.Compile("static Option<IAccount> Lookup(IAccount account) => account;").WarningsAndErrors.Single().Must().StartWith("Error CS0266");

   static readonly LibraryConsumer Consumer = new("""
                                                  using Compze.Abstractions;

                                                  interface IAccount {}
                                                  sealed class Account : IAccount {}
                                                  """);
}

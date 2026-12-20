using Compze.DependencyInjection;
using Compze.DependencyInjection.Abstractions;
using Compze.Must;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.Sql.Testing;
using Compze.TypeIdentifiers;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>Two builds that share a new database, each of which maps the types of an assembly that the other doesn't map, at a version above<br/>
/// 0: the first this assembly, at 1, the second Compze.Must, by its types' names, at 2. Both use the database before either stores in it,<br/>
/// and both store in it; then each is started again.</summary>
public class Two_builds_that_map_different_assemblies : BuildsSharingADomainDatabase
{
   readonly Receipt _storedByTheFirst = new(Guid.NewGuid(), accepted: true, refusalReason: null);
   Exception? _failureOfTheFirstRestarted;
   Exception? _failureOfTheSecondRestarted;
   Receipt? _readBackByTheFirst;
   string? _readBackByTheSecond;

   public override ValueTask InitializeAsync()
   {
      var firstStore = ABuild().RootResolver.Resolve<TheSpecificationsStore>();
      var secondStore = TheSecondBuild().RootResolver.Resolve<TheSpecificationsStore>();
      firstStore.Ids();
      secondStore.Ids();
      firstStore.Store(1, _storedByTheFirst);
      secondStore.Store(2, "stored by the second build");

      var firstRestarted = ABuild();
      var secondRestarted = TheSecondBuild();
      _failureOfTheFirstRestarted = RefusalOf(() => _readBackByTheFirst = firstRestarted.RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(1));
      _failureOfTheSecondRestarted = RefusalOf(() => _readBackByTheSecond = secondRestarted.RootResolver.Resolve<TheSpecificationsStore>().Read<string>(2));
      return ValueTask.CompletedTask;

      IDependencyInjectionContainer TheSecondBuild() =>
         ABuild(typeMap: new TypeMapBuilder().UseStableNameStrategyForAssemblyContaining<AssertionFailedException>().Build(),
                alsoRegister: registrar => registrar.OverrideSerializedDataVersionOfAssemblyContaining<AssertionFailedException>(2));
   }

   [EachSqlLayerTheory] public void the_first_build_started_again_uses_the_database() => _failureOfTheFirstRestarted.Must().BeNull();

   [EachSqlLayerTheory] public void the_second_build_started_again_uses_the_database() => _failureOfTheSecondRestarted.Must().BeNull();

   [EachSqlLayerTheory] public void the_first_build_reads_what_it_stored() => _readBackByTheFirst.Must().Be(_storedByTheFirst);

   [EachSqlLayerTheory] public void the_second_build_reads_what_it_stored() => _readBackByTheSecond.Must().Be("stored by the second build");
}

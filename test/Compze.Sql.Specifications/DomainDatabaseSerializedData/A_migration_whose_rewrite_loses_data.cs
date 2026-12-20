using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.TypeIdentifiers;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A build of version 1 migrates a database in which a build of version 0 stored a value that loses data when it is rewritten: an<br/>
/// <see cref="Abbreviation"/> of the whole text <c>Migration</c>, which version 1 reads as <c>Mig</c>.</summary>
public class A_migration_whose_rewrite_loses_data : BuildsSharingADomainDatabase
{
   Exception? _failure;
   Exception? _refusalOfTheMigratingContainer;
   Exception? _refusalOfAContainerOfVersion1;
   Exception? _refusalOfAContainerOfVersion0;
   Exception? _refusalOfAnotherMigration;

   public override async ValueTask InitializeAsync()
   {
      var typeIdOfAnAbbreviation = new TypeMapBuilder().MapTypesFromAssemblyContaining<Abbreviation>().Build().GetId(typeof(Abbreviation)).CanonicalString;
      ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>().StoreJson(1, typeIdOfAnAbbreviation, """{"Text":"Migration"}""");

      var theMigratingBuild = ABuild();
      _failure = await RefusalOfAsync(() => theMigratingBuild.RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync());
      _refusalOfTheMigratingContainer = RefusalOf(() => theMigratingBuild.RootResolver.Resolve<TheSpecificationsStore>().JsonOf(1));

      _refusalOfAContainerOfVersion1 = RefusalOf(() => ABuild().RootResolver.Resolve<TheSpecificationsStore>().JsonOf(1));
      _refusalOfAContainerOfVersion0 = RefusalOf(() => ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>().JsonOf(1));
      _refusalOfAnotherMigration = await RefusalOfAsync(() => ABuild().RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync());
   }

   [EachSqlLayerTheory] public void the_migration_fails() => _failure.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_failure_names_the_value() => _failure!.Message.Must().Contain("the value 1");

   [EachSqlLayerTheory] public void the_failure_names_what_the_rewrite_lost() => _failure!.Message.Must().Contain("Migration");

   [EachSqlLayerTheory] public void the_container_that_ran_the_migration_refuses_the_database_as_being_migrated() =>
      _refusalOfTheMigratingContainer!.Message.Must().Contain("is marked as being migrated");

   [EachSqlLayerTheory] public void a_container_of_version_1_refuses_the_database_as_being_migrated() =>
      _refusalOfAContainerOfVersion1!.Message.Must().Contain("is marked as being migrated");

   [EachSqlLayerTheory] public void a_container_of_version_0_refuses_the_database_as_being_migrated() =>
      _refusalOfAContainerOfVersion0!.Message.Must().Contain("is marked as being migrated");

   [EachSqlLayerTheory] public void another_migration_refuses_the_database_as_being_migrated() =>
      _refusalOfAnotherMigration!.Message.Must().Contain("is marked as being migrated");

   [EachSqlLayerTheory] public void the_refusals_say_to_restore_the_backup() => _refusalOfAContainerOfVersion1!.Message.Must().Contain("Restore the backup");
}

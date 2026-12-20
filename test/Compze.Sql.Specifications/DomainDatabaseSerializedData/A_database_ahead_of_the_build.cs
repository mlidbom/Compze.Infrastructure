using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A database that a build of version 2 stored data in, which a build of version 1 then uses.</summary>
public class A_database_ahead_of_the_build : BuildsSharingADomainDatabase
{
   Exception? _containersRefusal;
   Exception? _migratorsRefusal;

   public override async ValueTask InitializeAsync()
   {
      ABuild(version: 2).RootResolver.Resolve<TheSpecificationsStore>().Store(1, new Receipt(Guid.NewGuid(), accepted: true, refusalReason: null));
      _containersRefusal = RefusalOf(() => ABuild().RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(1));
      _migratorsRefusal = await RefusalOfAsync(() => ABuild().RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync());
   }

   [EachSqlLayerTheory] public void a_container_of_the_build_refuses_it() => _containersRefusal.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_containers_refusal_says_that_a_later_build_has_migrated_it() => _containersRefusal!.Message.Must().Contain("A later build has migrated the database");

   [EachSqlLayerTheory] public void the_containers_refusal_says_which_version_the_database_and_the_build_are_at() =>
      _containersRefusal!.Message.Must().Contain($"{StoredTypes.AssemblyName} is at 2 in the database and at 1 in the build");

   [EachSqlLayerTheory] public void the_migrator_of_the_build_refuses_it() => _migratorsRefusal.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_migrators_refusal_says_that_the_build_cant_migrate_it() => _migratorsRefusal!.Message.Must().Contain("This build can't migrate");
}

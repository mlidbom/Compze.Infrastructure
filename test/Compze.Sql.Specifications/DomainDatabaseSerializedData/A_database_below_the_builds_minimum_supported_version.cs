using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A database at version 1, which a build of version 3 that can migrate from version 2 at the earliest migrates.</summary>
public class A_database_below_the_builds_minimum_supported_version : BuildsSharingADomainDatabase
{
   Exception? _refusal;

   public override async ValueTask InitializeAsync()
   {
      ABuild().RootResolver.Resolve<TheSpecificationsStore>().Store(1, new Receipt(Guid.NewGuid(), accepted: true, refusalReason: null));
      _refusal = await RefusalOfAsync(() => ABuild(version: 3, minimumSupportedVersion: 2).RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync());
   }

   [EachSqlLayerTheory] public void the_migrator_refuses_it() => _refusal.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_refusal_says_which_version_the_database_is_at_and_the_oldest_the_build_migrates_from() =>
      _refusal!.Message.Must().Contain($"{StoredTypes.AssemblyName} is at 1 in the database, below 2");

   [EachSqlLayerTheory] public void the_refusal_says_to_migrate_with_an_earlier_build_first() => _refusal!.Message.Must().Contain("Migrate the database with an earlier build first");
}

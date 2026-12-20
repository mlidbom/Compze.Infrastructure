using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A build of version 1 migrates a database whose values a build of version 0 stored, while a container of that build still uses the<br/>
/// store and holds its lock, as an endpoint that was not stopped holds its process lock.</summary>
public class A_migration_while_a_store_is_in_use : BuildsSharingADomainDatabase
{
   string? _jsonBefore;
   Exception? _failure;
   string? _jsonAfter;

   public override async ValueTask InitializeAsync()
   {
      var originalStore = ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>();
      originalStore.Store(1, new Receipt(Guid.NewGuid(), accepted: false, refusalReason: "Too late"));
      _jsonBefore = originalStore.JsonOf(1);

      await using(originalStore.HoldItsLock())
         _failure = await RefusalOfAsync(() => ABuild().RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync());

      _jsonAfter = ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>().JsonOf(1);
   }

   [EachSqlLayerTheory] public void the_migration_fails() => _failure.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_failure_says_what_holds_the_stores_lock() => _failure!.Message.Must().Contain("using the specifications' store");

   [EachSqlLayerTheory] public void nothing_was_rewritten_and_a_container_of_version_0_still_uses_the_database() => _jsonAfter.Must().Be(_jsonBefore);
}

using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A build of version 1 migrates a database in which a build of version 0 stored a value of a type that version 1 doesn't map.</summary>
public class A_migration_of_a_value_of_a_type_the_build_doesnt_map : BuildsSharingADomainDatabase
{
   readonly string _unmappedTypeId = $"{Guid.NewGuid()}, 0";
   string? _jsonBefore;
   Exception? _failure;
   string? _jsonAfter;

   public override async ValueTask InitializeAsync()
   {
      var originalStore = ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>();
      originalStore.Store(1, new Receipt(Guid.NewGuid(), accepted: false, refusalReason: "Too late"));
      originalStore.StoreJson(2, _unmappedTypeId, "{}");
      _jsonBefore = originalStore.JsonOf(1);

      _failure = await RefusalOfAsync(() => ABuild().RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync());

      _jsonAfter = ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>().JsonOf(1);
   }

   [EachSqlLayerTheory] public void the_migration_fails() => _failure.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_failure_names_the_type() => _failure!.Message.Must().Contain(_unmappedTypeId);

   [EachSqlLayerTheory] public void nothing_was_rewritten_and_a_container_of_version_0_still_uses_the_database() => _jsonAfter.Must().Be(_jsonBefore);
}

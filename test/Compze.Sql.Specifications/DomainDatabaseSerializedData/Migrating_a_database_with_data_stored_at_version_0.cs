using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A build of version 1 migrates a database whose values a build of version 0 stored, with the members that version 1 renamed under<br/>
/// their names of version 0.</summary>
public class Migrating_a_database_with_data_stored_at_version_0 : BuildsSharingADomainDatabase
{
   readonly Receipt _stored = new(Guid.NewGuid(), accepted: false, refusalReason: "Too late");
   string? _jsonAtVersion0;
   SerializedDataMigrationResult? _migration;
   string? _jsonAfterTheMigration;
   Receipt? _readBack;
   Receipt? _readBackByTheMigratingContainer;
   SerializedDataVersions? _versions;
   SerializedDataMigrationResult? _secondMigration;

   public override async ValueTask InitializeAsync()
   {
      var originalStore = ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>();
      originalStore.Store(1, _stored);
      originalStore.Store(2, new Receipt(Guid.NewGuid(), accepted: true, refusalReason: null));
      _jsonAtVersion0 = originalStore.JsonOf(1);

      var theMigratingBuild = ABuild();
      _migration = await theMigratingBuild.RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync();
      _readBackByTheMigratingContainer = theMigratingBuild.RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(1);

      var migratedStore = ABuild().RootResolver.Resolve<TheSpecificationsStore>();
      _jsonAfterTheMigration = migratedStore.JsonOf(1);
      _readBack = migratedStore.Read<Receipt>(1);
      _versions = await ABuild().RootResolver.Resolve<ISerializedDataMigrator>().GetDatabaseVersionsAsync();
      _secondMigration = await ABuild().RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync();
   }

   [EachSqlLayerTheory] public void the_values_were_stored_under_the_names_of_version_0() => _jsonAtVersion0.Must().Contain("\"Offer\"");

   [EachSqlLayerTheory] public void the_migration_was_from_version_0() => _migration!.SourceVersions.ByAssemblyName.ContainsKey(StoredTypes.AssemblyName).Must().BeFalse();

   [EachSqlLayerTheory] public void the_migration_was_to_version_1() => _migration!.TargetVersions.ByAssemblyName[StoredTypes.AssemblyName].Must().Be(1);

   [EachSqlLayerTheory] public void it_rewrote_both_stored_values() => _migration!.RewrittenValueCount.Must().Be(2L);

   [EachSqlLayerTheory] public void the_value_is_stored_under_its_members_names_of_version_1() => _jsonAfterTheMigration.Must().Contain("\"MessageId\"");

   [EachSqlLayerTheory] public void the_value_is_no_longer_stored_under_its_members_names_of_version_0() => _jsonAfterTheMigration.Must().NotContain("\"Offer\"");

   [EachSqlLayerTheory] public void a_container_of_version_1_reads_the_value() => _readBack.Must().Be(_stored);

   [EachSqlLayerTheory] public void the_container_that_migrated_it_reads_the_value() => _readBackByTheMigratingContainer.Must().Be(_stored);

   [EachSqlLayerTheory] public void the_database_is_at_version_1() => _versions!.ByAssemblyName[StoredTypes.AssemblyName].Must().Be(1);

   [EachSqlLayerTheory] public void migrating_it_again_rewrites_nothing() => _secondMigration!.RewrittenValueCount.Must().Be(0L);
}

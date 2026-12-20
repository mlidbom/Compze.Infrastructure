using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A build of version 1 migrates a database whose values a build of version 0 stored, with the migrator of a container cloned from<br/>
/// the build's container, which hasn't used the database: the clone shares the source's schema manager, as Compze's hosting clones an<br/>
/// endpoint's container.</summary>
public class Migrating_from_a_cloned_container : BuildsSharingADomainDatabase
{
   readonly Receipt _stored = new(Guid.NewGuid(), accepted: false, refusalReason: "Too late");
   SerializedDataMigrationResult? _migration;
   Receipt? _readBackByTheClone;
   Receipt? _readBackByTheSource;

   public override async ValueTask InitializeAsync()
   {
      ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>().Store(1, _stored);

      var source = ABuild();
      var clone = ACloneOf(source);
      _migration = await clone.RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync();
      _readBackByTheClone = clone.RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(1);
      _readBackByTheSource = source.RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(1);
   }

   [EachSqlLayerTheory] public void the_clones_migrator_rewrote_the_stored_value() => _migration!.RewrittenValueCount.Must().Be(1L);

   [EachSqlLayerTheory] public void the_clone_reads_the_value() => _readBackByTheClone.Must().Be(_stored);

   [EachSqlLayerTheory] public void the_source_reads_the_value() => _readBackByTheSource.Must().Be(_stored);
}

using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A database that a build stored data in, and whose every row was then deleted, as a test database pool empties a database it<br/>
/// lends again: it is a new database to the next build, whatever version that build declares.</summary>
public class A_database_whose_every_row_was_deleted : BuildsSharingADomainDatabase
{
   readonly Receipt _stored = new(Guid.NewGuid(), accepted: true, refusalReason: null);
   Receipt? _readBack;
   SerializedDataVersions? _versions;

   public override async ValueTask InitializeAsync()
   {
      ABuild().RootResolver.Resolve<TheSpecificationsStore>().Store(1, new Receipt(Guid.NewGuid(), accepted: false, refusalReason: "Too late"));
      await DeleteEveryRowAsync();

      var laterStore = ABuild(version: 2).RootResolver.Resolve<TheSpecificationsStore>();
      laterStore.Store(2, _stored);
      _readBack = laterStore.Read<Receipt>(2);
      _versions = await ABuild(version: 2).RootResolver.Resolve<ISerializedDataMigrator>().GetDatabaseVersionsAsync();
   }

   [EachSqlLayerTheory] public void a_container_of_a_later_build_stores_in_it_and_reads_back_what_it_stored() => _readBack.Must().Be(_stored);

   [EachSqlLayerTheory] public void it_is_at_the_version_of_the_later_build() => _versions!.ByAssemblyName[StoredTypes.AssemblyName].Must().Be(2);
}

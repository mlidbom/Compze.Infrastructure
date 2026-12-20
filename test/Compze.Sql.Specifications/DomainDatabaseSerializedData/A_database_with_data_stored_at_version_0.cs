using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A database with data that a build of version 0 stored, as a build stored it before versions were recorded: it records no version<br/>
/// of the assembly, which is at 0.</summary>
public class A_database_with_data_stored_at_version_0 : BuildsSharingADomainDatabase
{
   Exception? _refusal;
   Exception? _refusalAfterReadingTheVersions;
   SerializedDataVersions? _versions;

   public override async ValueTask InitializeAsync()
   {
      ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>().Store(1, new Receipt(Guid.NewGuid(), accepted: false, refusalReason: "Too late"));
      _refusal = RefusalOf(() => ABuild().RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(1));
      var aBuildThatReadTheVersions = ABuild();
      _versions = await aBuildThatReadTheVersions.RootResolver.Resolve<ISerializedDataMigrator>().GetDatabaseVersionsAsync();
      _refusalAfterReadingTheVersions = RefusalOf(() => aBuildThatReadTheVersions.RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(1));
   }

   [EachSqlLayerTheory] public void a_container_of_version_1_refuses_it() => _refusal.Must().NotBeNull();

   [EachSqlLayerTheory] public void a_container_of_version_1_that_read_the_databases_versions_refuses_it_too() => _refusalAfterReadingTheVersions.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_refusal_says_which_version_the_database_and_the_build_are_at() =>
      _refusal!.Message.Must().Contain($"{StoredTypes.AssemblyName} is at 0 in the database and at 1 in the build");

   [EachSqlLayerTheory] public void the_refusal_says_to_run_the_migration_first() => _refusal!.Message.Must().Contain("Run the application's migration of the database first");

   [EachSqlLayerTheory] public void it_is_at_version_0() => _versions!.ByAssemblyName.ContainsKey(StoredTypes.AssemblyName).Must().BeFalse();
}

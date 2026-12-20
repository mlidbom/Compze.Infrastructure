using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A build of version 1 uses a new database, and records its version, before anything is stored in it. A build of version 2 then uses<br/>
/// the database: the version recorded is compared with its own, though the database contains no stored data.</summary>
public class Two_builds_of_different_versions_on_a_new_database : BuildsSharingADomainDatabase
{
   Exception? _refusalOfTheLaterBuild;
   SerializedDataVersions? _versions;

   public override async ValueTask InitializeAsync()
   {
      ABuild().RootResolver.Resolve<TheSpecificationsStore>().Ids();
      _refusalOfTheLaterBuild = RefusalOf(() => ABuild(version: 2).RootResolver.Resolve<TheSpecificationsStore>().Ids());
      _versions = await ABuild().RootResolver.Resolve<ISerializedDataMigrator>().GetDatabaseVersionsAsync();
   }

   [EachSqlLayerTheory] public void the_later_build_refuses_the_database() => _refusalOfTheLaterBuild.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_refusal_says_which_version_the_database_and_the_build_are_at() =>
      _refusalOfTheLaterBuild!.Message.Must().Contain($"{StoredTypes.AssemblyName} is at 1 in the database and at 2 in the build");

   [EachSqlLayerTheory] public void the_database_stays_at_the_version_of_the_build_that_used_it_first() => _versions!.ByAssemblyName[StoredTypes.AssemblyName].Must().Be(1);
}

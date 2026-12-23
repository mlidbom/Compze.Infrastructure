using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.TypeIdentifiers;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>Two builds include an empty assembly in their type maps. The first declares version 2 and stores data.<br/>
/// The second declares version 3 and tries to use the same database.</summary>
public class An_assembly_with_a_version_but_no_types : BuildsSharingADomainDatabase
{
   SerializedDataVersions? _versions;
   Exception? _refusal;

   public override async ValueTask InitializeAsync()
   {
      ABuild(typeMap: WithOrdersValuesAt(2)).RootResolver.Resolve<TheSpecificationsStore>().Store(1, "stored by the first build");
      _versions = await ABuild(typeMap: WithOrdersValuesAt(3)).RootResolver.Resolve<ISerializedDataMigrator>().GetDatabaseVersionsAsync();
      _refusal = RefusalOf(() => ABuild(typeMap: WithOrdersValuesAt(3)).RootResolver.Resolve<TheSpecificationsStore>().Ids());
   }

   [EachSqlLayerTheory] public void the_database_records_its_version() => _versions!.ByAssemblyName["Orders.Values"].Must().Be(2);

   [EachSqlLayerTheory] public void the_later_build_refuses_the_earlier_version() =>
      _refusal!.Message.Must().Contain("Orders.Values is at 2 in the database and at 3 in the build");

   static ITypeMap WithOrdersValuesAt(int version) => new TypeMapBuilder().MapTypesFromAssembly(AssemblyWithNoTypes.Declaring("Orders.Values", version)).Build();
}

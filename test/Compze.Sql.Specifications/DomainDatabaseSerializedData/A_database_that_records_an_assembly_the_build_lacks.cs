using System.Reflection;
using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.TypeIdentifiers;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A database that an earlier build, with this assembly at version 1 and Orders.Values at 2, stored data in. The next build has this<br/>
/// assembly at version 2, and no Orders.Values: what its migrator says, and what the database is like after it.</summary>
public class A_database_that_records_an_assembly_the_build_lacks : BuildsSharingADomainDatabase
{
   readonly Receipt _stored = new(Guid.NewGuid(), accepted: true, refusalReason: null);
   Exception? _refusalToGetTheVersions;
   Exception? _refusalToMigrate;
   Receipt? _readByAnEndpointThatDoesntMapTheAssembly;

   public override async ValueTask InitializeAsync()
   {
      ABuild(typeMap: AlsoMapping(OrdersValues)).RootResolver.Resolve<TheSpecificationsStore>().Store(1, _stored);

      _refusalToGetTheVersions = await RefusalOfAsync(() => MigratorOfTheNextBuild().GetDatabaseVersionsAsync());
      _refusalToMigrate = await RefusalOfAsync(() => MigratorOfTheNextBuild().MigrateAsync());
      _readByAnEndpointThatDoesntMapTheAssembly = ABuild().RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(1);
   }

   [EachSqlLayerTheory] public void the_migrator_refuses_to_get_its_versions() => _refusalToGetTheVersions.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_migrator_refuses_to_migrate_it_with_the_same_message() => _refusalToMigrate!.Message.Must().Be(_refusalToGetTheVersions!.Message);

   [EachSqlLayerTheory] public void the_refusal_names_the_assembly_and_its_version() => _refusalToMigrate!.Message.Must().Contain("Orders.Values, at version 2");

   [EachSqlLayerTheory] public void the_refusal_doesnt_name_an_assembly_that_the_build_has() => _refusalToMigrate!.Message.Must().NotContain(StoredTypes.AssemblyName);

   [EachSqlLayerTheory] public void an_endpoint_that_doesnt_map_the_assembly_still_uses_the_database() => _readByAnEndpointThatDoesntMapTheAssembly.Must().Be(_stored);

   [EachSqlLayerTheory] public async Task once_the_build_maps_the_assembly_the_database_is_migrated()
   {
      var migration = await MigratorOfTheNextBuild(OrdersValues).MigrateAsync();

      migration.RewrittenValueCount.Must().Be(1L);
      migration.TargetVersions.ByAssemblyName["Orders.Values"].Must().Be(2);
   }

   [EachSqlLayerTheory] public async Task once_the_refusals_statement_has_removed_the_record_the_database_is_migrated()
   {
      await ExecuteByHandAsync(StatementInTheRefusal("DELETE"));

      (await MigratorOfTheNextBuild().GetDatabaseVersionsAsync()).Must().Be(StoredTypes.ThisAssemblyAt(1));
      (await MigratorOfTheNextBuild().MigrateAsync()).RewrittenValueCount.Must().Be(1L);
      (await MigratorOfTheNextBuild().GetDatabaseVersionsAsync()).Must().Be(StoredTypes.ThisAssemblyAt(2));
   }

   [EachSqlLayerTheory] public async Task once_the_refusals_statement_has_renamed_the_record_the_renamed_assembly_is_at_the_recorded_version()
   {
      await ExecuteByHandAsync(StatementInTheRefusal("UPDATE").Replace("<its new name>", "Orders.Amounts", StringComparison.Ordinal));

      var versions = await MigratorOfTheNextBuild(AssemblyWithNoTypes.Declaring("Orders.Amounts", serializedDataVersion: 3)).GetDatabaseVersionsAsync();
      versions.ByAssemblyName["Orders.Amounts"].Must().Be(2);
   }

   static Assembly OrdersValues => AssemblyWithNoTypes.Declaring("Orders.Values", serializedDataVersion: 2);

   ISerializedDataMigrator MigratorOfTheNextBuild(params Assembly[] alsoMapped) =>
      ABuild(version: 2, typeMap: AlsoMapping(alsoMapped)).RootResolver.Resolve<ISerializedDataMigrator>();

   static ITypeMap AlsoMapping(params Assembly[] assemblies) =>
      assemblies.Aggregate(new TypeMapBuilder().MapTypesFromAssemblyContaining<Receipt>(), (map, assembly) => map.MapTypesFromAssembly(assembly)).Build();

   ///<summary>The statement in the refusal that starts with <paramref name="keyword"/>, which ends its line.</summary>
   string StatementInTheRefusal(string keyword) =>
      _refusalToMigrate!.Message.Split('\n').Select(it => it.Trim()).Single(it => it.Contains($"{keyword} ", StringComparison.Ordinal))
                        .Split(": ")[^1];
}

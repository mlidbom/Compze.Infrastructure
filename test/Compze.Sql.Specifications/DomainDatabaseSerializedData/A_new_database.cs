using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.Sql.Testing;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

public class A_new_database : BuildsSharingADomainDatabase
{
   readonly Receipt _stored = new(Guid.NewGuid(), accepted: false, refusalReason: "Too late");
   Receipt? _readBack;
   SerializedDataVersions? _versions;

   public A_new_database() {}

   protected A_new_database(TestDatabaseSchemas schemas) : base(schemas) {}

   public override async ValueTask InitializeAsync()
   {
      var build = ABuild();
      StoreOf(build).Store(1, _stored);
      _readBack = StoreOf(build).Read<Receipt>(1);
      _versions = await MigratorOf(ABuild()).GetDatabaseVersionsAsync();
   }

   [EachSqlLayerTheory] public void a_container_of_a_build_stores_in_it_and_reads_back_what_it_stored() => _readBack.Must().Be(_stored);

   [EachSqlLayerTheory] public void it_records_only_the_assembly_that_declares_a_version() => _versions.Must().Be(StoredTypes.ThisAssemblyAt(StoredTypes.TheBuildsVersion));

   public class whose_schema_its_users_create : A_new_database
   {
      public whose_schema_its_users_create() : base(TestDatabaseSchemas.CreatedByTheirUsers) {}

      //todo:compze: Compze.xUnitMatrix runs matrix facts only in the declaring class. Once inherited facts run too,
      //   remove these two declarations and keep the facts on DomainDatabaseSerializedData.A_new_database alone.
      [EachSqlLayerTheory] public void it_stores_and_reads_back_the_value() => a_container_of_a_build_stores_in_it_and_reads_back_what_it_stored();

      [EachSqlLayerTheory] public void it_records_the_builds_versions() => it_records_only_the_assembly_that_declares_a_version();
   }
}

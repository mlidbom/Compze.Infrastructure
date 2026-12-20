using System.Transactions;
using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A migration started inside a transaction of the caller's, which it can't own the commit of.</summary>
public class Migrating_inside_a_transaction : BuildsSharingADomainDatabase
{
   Exception? _refusal;

   public override async ValueTask InitializeAsync()
   {
      ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>().Store(1, new Receipt(Guid.NewGuid(), accepted: false, refusalReason: "Too late"));
      var migrator = ABuild().RootResolver.Resolve<ISerializedDataMigrator>();
      using var callersTransaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
      _refusal = await RefusalOfAsync(() => migrator.MigrateAsync());
   }

   [EachSqlLayerTheory] public void the_migrator_refuses_to_run() => _refusal.Must().NotBeNull();

   [EachSqlLayerTheory] public void the_refusal_says_to_start_it_outside_any_transaction() => _refusal!.Message.Must().Contain("Start it outside any transaction");
}

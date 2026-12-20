using System.Diagnostics;
using Compze.DependencyInjection;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.SystemBX.ReactiveBX;
using Microsoft.Data.SqlClient.Diagnostics;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Sql.Specifications.ConnectionOpening;

public class When_SqlClient_starts_opening_a_migration_connection : BuildsSharingADomainDatabase
{
   ///<summary>The first read initializes the schema and loads SqlClient. The next opens only the migration connection.<br/>
   /// The listeners see every open in the process. <see cref="AsyncLocal{T}"/> limits cancellation to this read.</summary>
   [EachSqlLayerTheory] public async Task cancellation_reaches_the_caller_with_its_token()
   {
      if(EachSqlLayerTheoryAttribute.SqlLayer != SqlLayer.MsSql) Assert.Skip("This specification cancels a connection at SqlClient's open event.");

      var migrator = ABuild().RootResolver.Resolve<ISerializedDataMigrator>();
      await migrator.GetDatabaseVersionsAsync(TestContext.Current.CancellationToken);

      using var cancellation = new CancellationTokenSource();
      var thisRead = new AsyncLocal<CancellationTokenSource?> { Value = cancellation };
      var subscriptions = SqlClientDiagnostics().Select(it => it.Subscribe(CancelOnOpen)).ToArray();
      try
      {
         var reading = migrator.GetDatabaseVersionsAsync(cancellation.Token);
         (await InvokingAsync(() => reading).Must().ThrowAsync<OperationCanceledException>()).Which.CancellationToken.Must().Be(cancellation.Token);
      }
      finally
      {
         foreach(var subscription in subscriptions) subscription.Dispose();
      }

      void CancelOnOpen(KeyValuePair<string, object?> notification)
      {
         if(notification.Value is SqlClientConnectionOpenBefore) thisRead.Value?.Cancel();
      }
   }

   static IEnumerable<DiagnosticListener> SqlClientDiagnostics()
   {
      var listeners = new List<DiagnosticListener>();
      DiagnosticListener.AllListeners.Subscribe(listeners.Add).Dispose();
      return listeners.Where(it => it.Name == "SqlClientDiagnosticListener");
   }
}

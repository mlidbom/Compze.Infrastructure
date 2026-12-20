using Compze.DependencyInjection;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Must;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.Threading;
using Xunit;

namespace Compze.Sql.Specifications.ProcessLocks;

public class Database_process_lock_diagnostics : BuildsSharingADomainDatabase
{
   [EachSqlLayerTheory] public async Task the_description_identifies_the_database_and_server_of_the_session_holding_the_lock()
   {
      var locks = ABuild().RootResolver.Resolve<IDatabaseProcessLocks>();
      var ran = await locks.TryRunWithLockHeldAsync("Orders", "processing orders", WaitTimeout.Zero, work: async session =>
      {
         var description = await locks.GetDatabaseDescriptionAsync();
         description.Must().Be($"{session.Database} on server {session.DataSource}");
      }, TestContext.Current.CancellationToken);

      ran.Must().BeTrue();
   }
}

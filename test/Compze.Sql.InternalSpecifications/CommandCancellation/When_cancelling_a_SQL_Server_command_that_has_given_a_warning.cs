using Compze.DependencyInjection;
using Compze.Must;
using Compze.Internals.Sql.MicrosoftSql.Connections;
using Compze.Sql.InternalSpecifications.TestInfrastructure;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Sql.InternalSpecifications.CommandCancellation;

public class When_cancelling_a_SQL_Server_command_that_has_given_a_warning
{
   ///<summary>SQL Server warns each time it compiles the join: "The join order has been enforced because a local join hint is used."<br/>
   /// The lock then tells that the command has come past the join.</summary>
   const string WarnThenLockAndWait = """
                                      DECLARE @Count int;
                                      SELECT @Count = COUNT(*) FROM (VALUES(1)) A(Id) INNER LOOP JOIN (VALUES(1)) B(Id) ON A.Id = B.Id OPTION(RECOMPILE);
                                      EXEC sp_getapplock @Resource = 'HasWarned', @LockMode = 'Exclusive', @LockOwner = 'Session';
                                      WAITFOR DELAY '00:00:20';
                                      """;

   const string IsTheLockHeld = "SELECT 1 - APPLOCK_TEST('public', 'HasWarned', 'Exclusive', 'Session')";

   public When_cancelling_a_SQL_Server_command_that_has_given_a_warning() =>
      Assert.SkipUnless(EachSqlLayerTheoryAttribute.SqlLayer == SqlLayer.MsSql, "This specification exercises SqlClient.");

   [EachSqlLayerTheory] public async Task the_caller_gets_a_cancellation_with_its_token()
   {
      await using var database = DomainDatabaseOnTheCurrentSqlLayer.Named(nameof(When_cancelling_a_SQL_Server_command_that_has_given_a_warning));
      var pool = database.Container.RootResolver.Resolve<IMsSqlConnectionPool>();
      using var cancellation = new CancellationTokenSource();
      var executing = pool.UseCommandAsync(command =>
      {
         command.CommandText = WarnThenLockAndWait;
         return command.ExecuteNonQueryAsync(cancellation.Token);
      }, cancellation.Token);

      while(!executing.IsCompleted && !1.Equals(pool.ExecuteScalar(IsTheLockHeld))) await Task.Delay(10, TestContext.Current.CancellationToken);
      await cancellation.CancelAsync();

      (await InvokingAsync(() => executing).Must().ThrowAsync<OperationCanceledException>()).Which.CancellationToken.Must().Be(cancellation.Token);
   }
}

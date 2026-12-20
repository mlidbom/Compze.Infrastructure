using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Transactions;
using Compze.DependencyInjection;
using Compze.Internals.Sql.Common.Connections;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Internals.Sql.MicrosoftSql.Connections;
using Compze.Internals.Sql.MySql.Connections;
using Compze.Internals.Sql.PostgreSql.Connections;
using Compze.Must;
using Compze.Sql.InternalSpecifications.TestInfrastructure;
using static Compze.Must.MustActions;
using Session = Compze.Internals.Sql.Common.Connections.ICompzeDbConnection<System.Data.Common.DbCommand, System.Data.Common.DbDataReader>;

namespace Compze.Sql.InternalSpecifications.ProcessLocks;

public class A_session_scoped_lock : IAsyncDisposable
{
   const string ApplicationName = "Compze session lock specification";
   readonly DomainDatabaseOnTheCurrentSqlLayer _database = DomainDatabaseOnTheCurrentSqlLayer.Named(nameof(A_session_scoped_lock));
   readonly string _key = Guid.NewGuid().ToString("N");
   readonly InvalidOperationException _failure = new("The operation failed while the session held the lock.");
   Session? _holder;
   bool _releaseAttempted;
   Operation? _operationThatFails;

   enum Operation { Take, Work, Release }

   public ValueTask DisposeAsync() => _database.DisposeAsync();

   [EachSqlLayerTheory] public void threads_sharing_an_instance_take_turns_even_without_a_server_lock()
   {
      var calls = new ConcurrentQueue<string>();
      switch(EachSqlLayerTheoryAttribute.SqlLayer)
      {
         case SqlLayer.MsSql: Check(_database.Container.RootResolver.Resolve<IMsSqlConnectionPool>().CreateSessionScopedLock(ApplicationName, OnTake, OnRelease)); break;
         case SqlLayer.MySql: Check(_database.Container.RootResolver.Resolve<IMySqlConnectionPool>().CreateSessionScopedLock(ApplicationName, OnTake, OnRelease)); break;
         case SqlLayer.PgSql: Check(_database.Container.RootResolver.Resolve<IPgSqlConnectionPool>().CreateSessionScopedLock(ApplicationName, OnTake, OnRelease)); break;
         default: throw new UnreachableException();
      }

      string.Join(" ", calls).Must().Be("take first release take second release");

      // No server lock here. Only the shared instance can keep the callbacks from overlapping.
      void OnTake(Session _) => calls.Enqueue("take");
      void OnRelease(Session _) => calls.Enqueue("release");

      void Check<TConnection>(SessionScopedLock<TConnection> shared) where TConnection : IPoolableConnection
      {
         var second = shared.RunWithLockHeld(_ =>
         {
            calls.Enqueue("first");
            var caller = new CallOnAThreadOfItsOwn<int>(() => shared.RunWithLockHeld(_ =>
            {
               calls.Enqueue("second");
               return 2;
            }));
            SpinWait.SpinUntil(() => caller.IsBlocked, TimeSpan.FromSeconds(5)).Must().BeTrue();
            return caller;
         });
         second.AwaitOutcome().Must().Be(2);
      }
   }

   [EachSqlLayerTheory] public void can_run_while_the_pool_that_created_it_has_lent_out_its_only_connection()
   {
      const string poolName = "Compze one connection";
      switch(EachSqlLayerTheoryAttribute.SqlLayer)
      {
         case SqlLayer.MsSql:
            var msSql = _database.Container.RootResolver.Resolve<IMsSqlConnectionPool>().CreateDedicatedPool(poolName, maxPoolSize: 1);
            msSql.UseConnection(_ => msSql.CreateSessionScopedLock(ApplicationName, Take, Release).RunWithLockHeld(Work));
            break;
         case SqlLayer.MySql:
            var mySql = _database.Container.RootResolver.Resolve<IMySqlConnectionPool>().CreateDedicatedPool(poolName, maxPoolSize: 1);
            mySql.UseConnection(_ => mySql.CreateSessionScopedLock(ApplicationName, Take, Release).RunWithLockHeld(Work));
            break;
         case SqlLayer.PgSql:
            var pgSql = _database.Container.RootResolver.Resolve<IPgSqlConnectionPool>().CreateDedicatedPool(poolName, maxPoolSize: 1);
            pgSql.UseConnection(_ => pgSql.CreateSessionScopedLock(ApplicationName, Take, Release).RunWithLockHeld(Work));
            break;
         default: throw new UnreachableException();
      }

      _releaseAttempted.Must().BeTrue();
      LockIsFree().Must().BeTrue();

      static void Work(Session session) => session.ExecuteNonQuery("SELECT 1");
   }

   [EachSqlLayerTheory] public void returns_the_result_of_work_on_the_holding_session_outside_the_ambient_transaction()
   {
      ReadCommittedTransaction.Run(() =>
      {
         var ambient = Transaction.Current;
         var result = EachSqlLayerTheoryAttribute.SqlLayer switch
         {
            SqlLayer.MsSql => MsSqlLock.RunWithLockHeld(Work),
            SqlLayer.MySql => MySqlLock.RunWithLockHeld(Work),
            SqlLayer.PgSql => PgSqlLock.RunWithLockHeld(Work),
            _              => throw new UnreachableException()
         };

         result.Must().Be(42);
         Transaction.Current.Must().Be(ambient);
      });

      _releaseAttempted.Must().BeTrue();
      LockIsFree().Must().BeTrue();

      int Work(Session session)
      {
         Transaction.Current.Must().BeNull();
         ReferenceEquals(_holder, session).Must().BeTrue();
         LockIsFree().Must().BeFalse();
         return Convert.ToInt32(session.ExecuteScalar("SELECT 42"), CultureInfo.InvariantCulture);
      }
   }

   [EachSqlLayerTheory] public void a_failed_take_skips_the_work_and_discards_the_session() =>
      VerifyFailure(Operation.Take);

   [EachSqlLayerTheory] public void failed_work_skips_the_release_command_and_discards_the_session() =>
      VerifyFailure(Operation.Work);

   [EachSqlLayerTheory] public void a_failed_release_discards_the_session() =>
      VerifyFailure(Operation.Release);

   void VerifyFailure(Operation operation)
   {
      _operationThatFails = operation;
      var ran = false;
      Invoking(Run).Must().Throw<InvalidOperationException>().Which.Must().Be(_failure);
      ran.Must().Be(operation != Operation.Take);
      _releaseAttempted.Must().Be(operation == Operation.Release);
      SpinWait.SpinUntil(LockIsFree, TimeSpan.FromSeconds(5)).Must().BeTrue();

      void Run()
      {
         switch(EachSqlLayerTheoryAttribute.SqlLayer)
         {
            case SqlLayer.MsSql: MsSqlLock.RunWithLockHeld(Work); break;
            case SqlLayer.MySql: MySqlLock.RunWithLockHeld(Work); break;
            case SqlLayer.PgSql: PgSqlLock.RunWithLockHeld(Work); break;
            default: throw new UnreachableException();
         }
      }

      void Work(Session session)
      {
         ran = true;
         ReferenceEquals(_holder, session).Must().BeTrue();
         if(operation == Operation.Work) throw _failure;
      }
   }

   SessionScopedLock<ICompzeMsSqlConnection> MsSqlLock => _database.Container.RootResolver.Resolve<IMsSqlConnectionPool>().CreateSessionScopedLock(ApplicationName, Take, Release);
   SessionScopedLock<ICompzeMySqlConnection> MySqlLock => _database.Container.RootResolver.Resolve<IMySqlConnectionPool>().CreateSessionScopedLock(ApplicationName, Take, Release);
   SessionScopedLock<ICompzeNpgsqlConnection> PgSqlLock => _database.Container.RootResolver.Resolve<IPgSqlConnectionPool>().CreateSessionScopedLock(ApplicationName, Take, Release);

   void Take(Session session)
   {
      Transaction.Current.Must().BeNull();
      _holder = session;
      session.ExecuteNonQuery(EachSqlLayerTheoryAttribute.SqlLayer switch
      {
         SqlLayer.MsSql => $"EXEC sp_getapplock @Resource = '{_key}', @LockMode = 'Exclusive', @LockOwner = 'Session'",
         SqlLayer.MySql => $"SELECT GET_LOCK('{_key}', 5)",
         SqlLayer.PgSql => $"SELECT pg_advisory_lock(hashtext('{_key}'), 1)",
         _              => throw new UnreachableException()
      });
      LockIsFree().Must().BeFalse();
      if(_operationThatFails == Operation.Take) throw _failure;
   }

   void Release(Session session)
   {
      _releaseAttempted = true;
      Transaction.Current.Must().BeNull();
      ReferenceEquals(_holder, session).Must().BeTrue();
      if(_operationThatFails == Operation.Release) throw _failure;
      session.ExecuteNonQuery(EachSqlLayerTheoryAttribute.SqlLayer switch
      {
         SqlLayer.MsSql => $"EXEC sp_releaseapplock @Resource = '{_key}', @LockOwner = 'Session'",
         SqlLayer.MySql => $"SELECT RELEASE_LOCK('{_key}')",
         SqlLayer.PgSql => $"SELECT pg_advisory_unlock(hashtext('{_key}'), 1)",
         _              => throw new UnreachableException()
      });
   }

   ///<summary>Asks a second session whether the lock is free. PostgreSQL lists the two integer keys of<br/>
   /// <c>pg_advisory_lock</c> as <c>classid</c> and <c>objid</c>, with <c>objsubid</c> 2.</summary>
   bool LockIsFree() => Convert.ToBoolean(_database.ExecuteScalar(EachSqlLayerTheoryAttribute.SqlLayer switch
   {
      SqlLayer.MsSql => $"SELECT APPLOCK_TEST('public', '{_key}', 'Exclusive', 'Session')",
      SqlLayer.MySql => $"SELECT IS_FREE_LOCK('{_key}')",
      SqlLayer.PgSql => $"""
                         SELECT NOT EXISTS (SELECT FROM pg_locks WHERE locktype = 'advisory' AND granted
                            AND database = (SELECT oid FROM pg_database WHERE datname = current_database())
                            AND classid = hashtext('{_key}')::oid AND objid = 1 AND objsubid = 2)
                         """,
      _              => throw new UnreachableException()
   }), CultureInfo.InvariantCulture);
}

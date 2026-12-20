using Compze.Internals.Sql.Common._internal;
using Compze.Internals.Sql.Common.Connections;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Internals.Sql.MicrosoftSql.Commands;
using Microsoft.Data.SqlClient;
using Compze.Threading.Tasks;

namespace Compze.Internals.Sql.MicrosoftSql.Connections;

public interface IMsSqlConnectionPool : IDbConnectionPool<ICompzeMsSqlConnection, SqlCommand, SqlDataReader>
{
   bool IDbConnectionPool<ICompzeMsSqlConnection, SqlCommand, SqlDataReader>.IsCommandCancellation(System.Data.Common.DbException failure) =>
      failure is SqlException sql && SqlExceptions.MsSql.IsCommandCancellation(sql);

   bool IDbConnectionPool<ICompzeMsSqlConnection, SqlCommand, SqlDataReader>.IsCommandCancellation(InvalidOperationException failure) =>
      SqlExceptions.MsSql.IsCommandCancellation(failure);

   internal static IMsSqlConnectionPool CreateInstance(string connectionString) => CreateInstance(ConfiguredConnectionSource<SqlConnection, SqlConnectionStringBuilder>.For(connectionString, SqlConnection.ClearPool));
   internal static MsSqlConnectionPool CreateInstance(ConnectionSource<SqlConnection, SqlConnectionStringBuilder> connectionSource) => new(connectionSource);

   ///<summary>Where its connections to its database come from: what a caller needs to open a dedicated, long-held session to the same<br/>
   /// database, outside the pool's fresh-connection-per-operation model (the endpoint catalog's process lock is such a session).</summary>
   internal ConnectionSource<SqlConnection, SqlConnectionStringBuilder> ConnectionSource { get; }

   ///<summary>Creates a dedicated pool of up to <paramref name="maxPoolSize"/> connections to the same database.<br/>
   /// Use a distinct <paramref name="applicationName"/> so the driver allocates a separate pool.</summary>
   IMsSqlConnectionPool CreateDedicatedPool(string applicationName, int maxPoolSize) =>
      CreateInstance(ConnectionSource.GetDedicatedPoolSource(it =>
      {
         it.ApplicationName = applicationName;
         it.MinPoolSize = 0;
         it.MaxPoolSize = maxPoolSize;
      }));

   ///<summary>Dedicated source for sessions holding locks. Uses <paramref name="applicationName"/> and the driver's<br/>
   /// default pool sizes independently of the settings for ordinary connections. Disables automatic enlistment.</summary>
   internal ConnectionSource<SqlConnection, SqlConnectionStringBuilder> GetLockSessionSource(string applicationName) =>
      ConnectionSource.WithConnectionSettings(it =>
      {
         var driverDefaults = new SqlConnectionStringBuilder();
         it.ApplicationName = applicationName;
         it.MinPoolSize = driverDefaults.MinPoolSize;
         it.MaxPoolSize = driverDefaults.MaxPoolSize;
         it.Enlist = false;
      });

   ///<summary>A <see cref="SessionScopedLock{TConnection}"/> on this database. Use a distinct <paramref name="applicationName"/> for<br/>
   /// the dedicated driver pool. Supply synchronous commands that throw if <paramref name="takeLock"/> cannot acquire the lock<br/>
   /// or <paramref name="releaseLock"/> cannot release it. Both run on the same open session as the work.</summary>
   SessionScopedLock<ICompzeMsSqlConnection> CreateSessionScopedLock(string applicationName, Action<ICompzeMsSqlConnection> takeLock, Action<ICompzeMsSqlConnection> releaseLock)
   {
      var lockSessionSource = GetLockSessionSource(applicationName);
      return new(() => ICompzeMsSqlConnection.Create(lockSessionSource), takeLock, releaseLock);
   }

   internal sealed class MsSqlConnectionPool(ConnectionSource<SqlConnection, SqlConnectionStringBuilder> connectionSource)
      : DatabaseServerConnectionPool<ICompzeMsSqlConnection, SqlCommand, SqlDataReader>(connectionSource, () => ICompzeMsSqlConnection.Create(connectionSource)), IMsSqlConnectionPool
   {
      public ConnectionSource<SqlConnection, SqlConnectionStringBuilder> ConnectionSource { get; } = connectionSource;

      public override async Task<TResult> UseConnectionAsync<TResult>(Func<ICompzeMsSqlConnection, Task<TResult>> func, CancellationToken cancellationToken)
      {
         try
         {
            return await base.UseConnectionAsync(func, cancellationToken).caf();
         }
         catch(SqlException failure) when(cancellationToken.IsCancellationRequested && SqlExceptions.MsSql.IsCommandCancellation(failure))
         {
            throw new OperationCanceledException(failure.Message, failure, cancellationToken);
         }
         catch(InvalidOperationException failure) when(cancellationToken.IsCancellationRequested && SqlExceptions.MsSql.IsCommandCancellation(failure))
         {
            throw new OperationCanceledException(failure.Message, failure, cancellationToken);
         }
      }
   }
}

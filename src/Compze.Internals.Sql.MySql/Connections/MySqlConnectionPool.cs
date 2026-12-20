using Compze.Threading.Tasks;
using Compze.Internals.Sql.Common._internal;
using Compze.Internals.Sql.Common.Connections;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Internals.Sql.MySql._private;
using Compze.Internals.Sql.MySql.Commands;
using MySqlConnector;

namespace Compze.Internals.Sql.MySql.Connections;

public interface IMySqlConnectionPool : IDbConnectionPool<ICompzeMySqlConnection, MySqlCommand, MySqlDataReader>
{
   bool IDbConnectionPool<ICompzeMySqlConnection, MySqlCommand, MySqlDataReader>.IsCommandCancellation(System.Data.Common.DbException failure) =>
      failure is MySqlException mysql && SqlExceptions.MySql.IsCommandCancellation(mysql);

   internal static IMySqlConnectionPool CreateInstance(string connectionString) => CreateInstance(ConfiguredConnectionSource<MySqlConnection, MySqlConnectionStringBuilder>.For(connectionString, MySqlConnection.ClearPool));
   internal static MySqlConnectionPool CreateInstance(ConnectionSource<MySqlConnection, MySqlConnectionStringBuilder> connectionSource) => new(connectionSource.WithConnectionSettings(CompzeMySqlConnectionSettings.ApplyTo));

   ///<summary>Where its connections to its database come from, with the settings <see cref="CompzeMySqlConnectionSettings"/> applied: what a caller needs to<br/>
   /// open a dedicated, long-held session to the same database, outside the pool's fresh-connection-per-operation model (the endpoint catalog's<br/>
   /// process lock is such a session), with the settings the pool's own connections have.</summary>
   internal ConnectionSource<MySqlConnection, MySqlConnectionStringBuilder> ConnectionSource { get; }

   ///<summary>Creates a dedicated pool of up to <paramref name="maxPoolSize"/> connections to the same database.<br/>
   /// Use a distinct <paramref name="applicationName"/> so the driver allocates a separate pool.</summary>
   IMySqlConnectionPool CreateDedicatedPool(string applicationName, int maxPoolSize) =>
      CreateInstance(ConnectionSource.GetDedicatedPoolSource(it =>
      {
         it.ApplicationName = applicationName;
         it.MinimumPoolSize = 0;
         it.MaximumPoolSize = (uint)maxPoolSize;
      }));

   ///<summary>Dedicated source for sessions holding locks. Uses <paramref name="applicationName"/> and the driver's<br/>
   /// default pool sizes independently of the settings for ordinary connections.</summary>
   internal ConnectionSource<MySqlConnection, MySqlConnectionStringBuilder> GetLockSessionSource(string applicationName) =>
      ConnectionSource.WithConnectionSettings(it =>
      {
         var driverDefaults = new MySqlConnectionStringBuilder();
         it.ApplicationName = applicationName;
         it.MinimumPoolSize = driverDefaults.MinimumPoolSize;
         it.MaximumPoolSize = driverDefaults.MaximumPoolSize;
      });

   ///<summary>A <see cref="SessionScopedLock{TConnection}"/> on this database. Use a distinct <paramref name="applicationName"/> for<br/>
   /// the dedicated driver pool. Supply synchronous commands that throw if <paramref name="takeLock"/> cannot acquire the lock<br/>
   /// or <paramref name="releaseLock"/> cannot release it. Both run on the same open session as the work.</summary>
   SessionScopedLock<ICompzeMySqlConnection> CreateSessionScopedLock(string applicationName, Action<ICompzeMySqlConnection> takeLock, Action<ICompzeMySqlConnection> releaseLock)
   {
      var lockSessionSource = GetLockSessionSource(applicationName);
      return new(() => ICompzeMySqlConnection.Create(lockSessionSource), takeLock, releaseLock);
   }

   ///<summary>The pool of the connections of <paramref name="connectionSource"/>, which has Compze's settings: <see cref="CompzeMySqlConnectionSettings"/>.</summary>
   internal sealed class MySqlConnectionPool(ConnectionSource<MySqlConnection, MySqlConnectionStringBuilder> connectionSource)
      : DatabaseServerConnectionPool<ICompzeMySqlConnection, MySqlCommand, MySqlDataReader>(connectionSource, () => ICompzeMySqlConnection.Create(connectionSource)), IMySqlConnectionPool
   {
      public ConnectionSource<MySqlConnection, MySqlConnectionStringBuilder> ConnectionSource { get; } = connectionSource;

      public override async Task<TResult> UseConnectionAsync<TResult>(Func<ICompzeMySqlConnection, Task<TResult>> func, CancellationToken cancellationToken)
      {
         try
         {
            return await base.UseConnectionAsync(func, cancellationToken).caf();
         }
         catch(MySqlException failure) when(cancellationToken.IsCancellationRequested && SqlExceptions.MySql.IsCommandCancellation(failure))
         {
            throw new OperationCanceledException(failure.Message, failure, cancellationToken);
         }
      }
   }
}

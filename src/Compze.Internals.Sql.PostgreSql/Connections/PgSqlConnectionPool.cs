using Compze.Internals.Sql.Common._internal;
using Compze.Internals.Sql.Common.Connections;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Internals.Sql.PostgreSql._private;
using Npgsql;

namespace Compze.Internals.Sql.PostgreSql.Connections;

public interface IPgSqlConnectionPool : IDbConnectionPool<ICompzeNpgsqlConnection, NpgsqlCommand, NpgsqlDataReader>
{
   bool IDbConnectionPool<ICompzeNpgsqlConnection, NpgsqlCommand, NpgsqlDataReader>.IsCommandCancellation(System.Data.Common.DbException failure) =>
      failure is PostgresException { SqlState: PostgresErrorCodes.QueryCanceled };

   internal static IPgSqlConnectionPool CreateInstance(string connectionString) => CreateInstance(ConfiguredConnectionSource<NpgsqlConnection, NpgsqlConnectionStringBuilder>.For(connectionString, NpgsqlConnection.ClearPool));
   internal static PgSqlConnectionPool CreateInstance(ConnectionSource<NpgsqlConnection, NpgsqlConnectionStringBuilder> connectionSource) => new(connectionSource.WithConnectionSettings(CompzePgSqlConnectionSettings.ApplyTo));

   ///<summary>Where its connections to its database come from, with the settings <see cref="CompzePgSqlConnectionSettings"/> applied: what a caller needs to<br/>
   /// open a dedicated, long-held session to the same database, outside the pool's fresh-connection-per-operation model (the endpoint catalog's<br/>
   /// process lock is such a session), with the settings the pool's own connections have.</summary>
   internal ConnectionSource<NpgsqlConnection, NpgsqlConnectionStringBuilder> ConnectionSource { get; }

   ///<summary>Creates a dedicated pool of up to <paramref name="maxPoolSize"/> connections to the same database.<br/>
   /// Use a distinct <paramref name="applicationName"/> so the driver allocates a separate pool.</summary>
   IPgSqlConnectionPool CreateDedicatedPool(string applicationName, int maxPoolSize) =>
      CreateInstance(ConnectionSource.GetDedicatedPoolSource(it =>
      {
         it.ApplicationName = applicationName;
         it.MinPoolSize = 0;
         it.MaxPoolSize = maxPoolSize;
      }));

   ///<summary>Dedicated source for sessions holding locks. Uses <paramref name="applicationName"/> and the driver's<br/>
   /// default pool sizes independently of the settings for ordinary connections.</summary>
   internal ConnectionSource<NpgsqlConnection, NpgsqlConnectionStringBuilder> GetLockSessionSource(string applicationName) =>
      ConnectionSource.WithConnectionSettings(it =>
      {
         var driverDefaults = new NpgsqlConnectionStringBuilder();
         it.ApplicationName = applicationName;
         it.MinPoolSize = driverDefaults.MinPoolSize;
         it.MaxPoolSize = driverDefaults.MaxPoolSize;
      });

   ///<summary>A <see cref="SessionScopedLock{TConnection}"/> on this database. Use a distinct <paramref name="applicationName"/> for<br/>
   /// the dedicated driver pool. Supply synchronous commands that throw if <paramref name="takeLock"/> cannot acquire the lock<br/>
   /// or <paramref name="releaseLock"/> cannot release it. Both run on the same open session as the work.</summary>
   SessionScopedLock<ICompzeNpgsqlConnection> CreateSessionScopedLock(string applicationName, Action<ICompzeNpgsqlConnection> takeLock, Action<ICompzeNpgsqlConnection> releaseLock)
   {
      var lockSessionSource = GetLockSessionSource(applicationName);
      return new(() => ICompzeNpgsqlConnection.Create(lockSessionSource), takeLock, releaseLock);
   }

   ///<summary>The pool of the connections of <paramref name="connectionSource"/>, which has Compze's settings: <see cref="CompzePgSqlConnectionSettings"/>.</summary>
   internal sealed class PgSqlConnectionPool(ConnectionSource<NpgsqlConnection, NpgsqlConnectionStringBuilder> connectionSource)
      : DatabaseServerConnectionPool<ICompzeNpgsqlConnection, NpgsqlCommand, NpgsqlDataReader>(connectionSource, () => ICompzeNpgsqlConnection.Create(connectionSource)), IPgSqlConnectionPool
   {
      public ConnectionSource<NpgsqlConnection, NpgsqlConnectionStringBuilder> ConnectionSource { get; } = connectionSource;
   }
}

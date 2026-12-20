using Compze.Internals.Sql.Common.Connections;
using Compze.Internals.Sql.MicrosoftSql.Connections;
using Compze.Internals.Sql.MicrosoftSql.Schema;
using Compze.Internals.Sql.MySql.Connections;
using Compze.Internals.Sql.MySql.Schema;
using Compze.Internals.Sql.PostgreSql.Connections;
using Compze.Internals.Sql.PostgreSql.Schema;
using Session = Compze.Internals.Sql.Common.Connections.ICompzeDbConnection<System.Data.Common.DbCommand, System.Data.Common.DbDataReader>;

namespace Compze.Sql.Specifications.TestInfrastructure;

///<summary>A container's domain database, as a store of the specifications' own uses it on any engine: its schema, created before its first<br/>
/// use, and its connections, as the engine's connection pool lends them.</summary>
abstract class DomainDatabaseConnections
{
   ///<summary>Creates the database's schema, and makes the container's checks of the database, unless they have been.</summary>
   internal abstract void EnsureSchemaInitialized();

   ///<summary>Runs <paramref name="use"/> on a connection of the pool's, and returns what it returns.</summary>
   internal abstract TResult UseConnection<TResult>(Func<Session, TResult> use);

   internal sealed class MsSql(IMsSqlConnectionPool pool, MsSqlSqlLayerSchemaManager schemaManager) : DomainDatabaseConnections
   {
      readonly IMsSqlConnectionPool _pool = pool;
      readonly MsSqlSqlLayerSchemaManager _schemaManager = schemaManager;
      internal override void EnsureSchemaInitialized() => _schemaManager.EnsureSchemaInitialized();
      internal override TResult UseConnection<TResult>(Func<Session, TResult> use) => _pool.UseConnection(connection => use(connection));
   }

   internal sealed class MySql(IMySqlConnectionPool pool, MySqlSqlLayerSchemaManager schemaManager) : DomainDatabaseConnections
   {
      readonly IMySqlConnectionPool _pool = pool;
      readonly MySqlSqlLayerSchemaManager _schemaManager = schemaManager;
      internal override void EnsureSchemaInitialized() => _schemaManager.EnsureSchemaInitialized();
      internal override TResult UseConnection<TResult>(Func<Session, TResult> use) => _pool.UseConnection(connection => use(connection));
   }

   internal sealed class PgSql(IPgSqlConnectionPool pool, PgSqlSqlLayerSchemaManager schemaManager) : DomainDatabaseConnections
   {
      readonly IPgSqlConnectionPool _pool = pool;
      readonly PgSqlSqlLayerSchemaManager _schemaManager = schemaManager;
      internal override void EnsureSchemaInitialized() => _schemaManager.EnsureSchemaInitialized();
      internal override TResult UseConnection<TResult>(Func<Session, TResult> use) => _pool.UseConnection(connection => use(connection));
   }
}

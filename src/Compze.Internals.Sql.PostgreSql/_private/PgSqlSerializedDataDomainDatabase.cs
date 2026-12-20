using System.Data.Common;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.PostgreSql.Connections;
using Compze.Threading.Tasks;
using Holders = Compze.Internals.Sql.Common._internal.ProcessLocks.DatabaseProcessLockHolderSchemaStrings;
using Versions = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.Versions;
using MigrationUnderWay = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.MigrationUnderWay;

namespace Compze.Internals.Sql.PostgreSql._private;

///<summary>A PostgreSQL domain database, as the record of its serialized data and a migration of that data use it.</summary>
sealed class PgSqlSerializedDataDomainDatabase : ISerializedDataDomainDatabase
{
   ///<summary>The statements that create the record's tables, which every domain database's schema includes.</summary>
   internal static readonly IReadOnlyList<string> SchemaCreationStatements =
   [
      $"""
       CREATE TABLE IF NOT EXISTS {Versions.TableName}
       (
         {Versions.AssemblyName} VARCHAR({Versions.AssemblyNameLength}) NOT NULL,
         {Versions.Version}      INT          NOT NULL,

         PRIMARY KEY ( {Versions.AssemblyName} )
       )
       """,
      $"""
       CREATE TABLE IF NOT EXISTS {MigrationUnderWay.TableName}
       (
         {MigrationUnderWay.Id}       INT           NOT NULL,
         {MigrationUnderWay.Migrator} VARCHAR({MigrationUnderWay.MigratorLength}) NOT NULL,

         PRIMARY KEY ( {MigrationUnderWay.Id} )
       )
       """
   ];

   ///<summary>The name the database server shows for the session that a migration runs on.</summary>
   const string ApplicationNameOfTheMigrationsSession = "Compze serialized data migration";

   readonly IPgSqlConnectionPool _connectionPool;

   internal PgSqlSerializedDataDomainDatabase(IPgSqlConnectionPool connectionPool) => _connectionPool = connectionPool;

   ///<remarks>PostgreSQL keeps the names of the tables Compze creates, which no statement quotes, in lower case: so the names are compared whatever their case.</remarks>
   public string SelectTheTablesThatMayHoldStoredData { get; } =
      $"""
       SELECT format('%I.%I', schemaname, tablename) FROM pg_tables
       WHERE schemaname NOT IN ('pg_catalog', 'information_schema') AND schemaname !~ '^pg_(toast|temp)'
         AND upper(tablename) NOT IN ('{Versions.TableName.ToUpperInvariant()}', '{MigrationUnderWay.TableName.ToUpperInvariant()}', '{Holders.TableName.ToUpperInvariant()}')
       """;

   public async Task<DbConnection> OpenASessionOfItsOwnAsync(CancellationToken cancellationToken) =>
      await _connectionPool.SessionsThatHoldLocks(ApplicationNameOfTheMigrationsSession).OpenAsync(cancellationToken).caf();
}

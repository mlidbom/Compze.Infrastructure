using System.Data.Common;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.MicrosoftSql.Connections;
using Compze.Threading.Tasks;
using Holders = Compze.Internals.Sql.Common._internal.ProcessLocks.DatabaseProcessLockHolderSchemaStrings;
using Versions = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.Versions;
using MigrationUnderWay = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.MigrationUnderWay;

namespace Compze.Internals.Sql.MicrosoftSql._private;

///<summary>A SQL Server domain database, as the record of its serialized data and a migration of that data use it.</summary>
sealed class MsSqlSerializedDataDomainDatabase : ISerializedDataDomainDatabase
{
   ///<summary>The script that creates the record's tables, which every domain database's schema includes.</summary>
   internal static readonly string SchemaCreationSql =
      $"""

       IF NOT EXISTS(SELECT NAME FROM sys.tables WHERE name = '{Versions.TableName}')
           CREATE TABLE {Versions.TableName}
           (
               {Versions.AssemblyName} nvarchar({Versions.AssemblyNameLength}) NOT NULL CONSTRAINT PK_{Versions.TableName} PRIMARY KEY CLUSTERED,
               {Versions.Version}      int           NOT NULL
           );

       IF NOT EXISTS(SELECT NAME FROM sys.tables WHERE name = '{MigrationUnderWay.TableName}')
           CREATE TABLE {MigrationUnderWay.TableName}
           (
               {MigrationUnderWay.Id}       int            NOT NULL CONSTRAINT PK_{MigrationUnderWay.TableName} PRIMARY KEY CLUSTERED,
               {MigrationUnderWay.Migrator} nvarchar({MigrationUnderWay.MigratorLength}) NOT NULL
           );

       """;

   ///<summary>The name the database server shows for the session that a migration runs on.</summary>
   const string ApplicationNameOfTheMigrationsSession = "Compze serialized data migration";

   readonly IMsSqlConnectionPool _connectionPool;

   internal MsSqlSerializedDataDomainDatabase(IMsSqlConnectionPool connectionPool) => _connectionPool = connectionPool;

   public string SelectTheTablesThatMayHoldStoredData { get; } =
      $"""
       SELECT QUOTENAME(SCHEMA_NAME(schema_id)) + '.' + QUOTENAME(name) FROM sys.tables
       WHERE is_ms_shipped = 0
         AND name NOT IN ('{Versions.TableName}', '{MigrationUnderWay.TableName}', '{Holders.TableName}')
       """;

   public async Task<DbConnection> OpenASessionOfItsOwnAsync(CancellationToken cancellationToken) =>
      await _connectionPool.SessionsThatHoldLocks(ApplicationNameOfTheMigrationsSession).OpenAsync(cancellationToken).caf();
}

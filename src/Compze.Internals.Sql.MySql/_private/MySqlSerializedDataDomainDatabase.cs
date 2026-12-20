using System.Data.Common;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.MySql.Connections;
using Compze.Threading.Tasks;
using Holders = Compze.Internals.Sql.Common._internal.ProcessLocks.DatabaseProcessLockHolderSchemaStrings;
using Versions = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.Versions;
using MigrationUnderWay = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.MigrationUnderWay;

namespace Compze.Internals.Sql.MySql._private;

///<summary>A MySQL domain database, as the record of its serialized data and a migration of that data use it.</summary>
sealed class MySqlSerializedDataDomainDatabase : ISerializedDataDomainDatabase
{
   ///<summary>The script that creates the record's tables, which every domain database's schema includes.</summary>
   internal static readonly string SchemaCreationSql =
      $"""

        CREATE TABLE IF NOT EXISTS {Versions.TableName}
        (
            {Versions.AssemblyName} VARCHAR({Versions.AssemblyNameLength}) NOT NULL,
            {Versions.Version}      INT          NOT NULL,

            PRIMARY KEY ( {Versions.AssemblyName} )
        )
        ENGINE = InnoDB
        DEFAULT CHARACTER SET = utf8mb4;

        CREATE TABLE IF NOT EXISTS {MigrationUnderWay.TableName}
        (
            {MigrationUnderWay.Id}       INT           NOT NULL,
            {MigrationUnderWay.Migrator} VARCHAR({MigrationUnderWay.MigratorLength}) NOT NULL,

            PRIMARY KEY ( {MigrationUnderWay.Id} )
        )
        ENGINE = InnoDB
        DEFAULT CHARACTER SET = utf8mb4;

       """;

   ///<summary>The name the database server shows for the session that a migration runs on.</summary>
   const string ApplicationNameOfTheMigrationsSession = "Compze serialized data migration";

   readonly IMySqlConnectionPool _connectionPool;

   internal MySqlSerializedDataDomainDatabase(IMySqlConnectionPool connectionPool) => _connectionPool = connectionPool;

   ///<remarks>Where MySQL keeps table names in lower case, as on Windows, the record's tables are named so: so the names are compared whatever their case.</remarks>
   public string SelectTheTablesThatMayHoldStoredData { get; } =
      $"""
       SELECT CONCAT('`', REPLACE(TABLE_NAME, '`', '``'), '`') FROM information_schema.TABLES
       WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE = 'BASE TABLE'
         AND UPPER(TABLE_NAME) NOT IN ('{Versions.TableName.ToUpperInvariant()}', '{MigrationUnderWay.TableName.ToUpperInvariant()}', '{Holders.TableName.ToUpperInvariant()}')
       """;

   public async Task<DbConnection> OpenASessionOfItsOwnAsync(CancellationToken cancellationToken) =>
      await _connectionPool.SessionsThatHoldLocks(ApplicationNameOfTheMigrationsSession).OpenAsync(cancellationToken).caf();
}

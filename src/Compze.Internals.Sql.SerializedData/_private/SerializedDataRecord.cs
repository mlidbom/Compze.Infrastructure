using Compze.Internals.Contracts;
using System.Globalization;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.Common.Commands;
using Compze.Internals.Sql.Common.Connections;
using Compze.SerializedData;
using Compze.Threading.Tasks;
using Versions = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.Versions;
using MigrationUnderWay = Compze.Internals.Sql.Common._internal.SerializedData.SerializedDataRecordSchemaStrings.MigrationUnderWay;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>What a domain database records of its serialized data, read and written on a session of the database's: the version of each<br/>
/// assembly's data, and the mark that a migration is under way, in the tables <see cref="SerializedDataRecordSchemaStrings"/> names.</summary>
///<remarks>Its statements are the same on every engine, which take the parameters by the same names. What differs between the engines,<br/>
/// its <see cref="ISerializedDataDomainDatabase"/> says.</remarks>
sealed class SerializedDataRecord
{
   //refactor: Read and ContainsStoredData each have a synchronous twin and an asynchronous one, for the check, which the schema manager
   //   makes synchronously, and for the migrator. One form, once the schema managers create schemas asynchronously, as their todo asks.
   const string SelectTheVersions = $"SELECT {Versions.AssemblyName}, {Versions.Version} FROM {Versions.TableName}";
   const string SelectTheMigrator = $"SELECT {MigrationUnderWay.Migrator} FROM {MigrationUnderWay.TableName}";
   const string InsertTheMark = $"INSERT INTO {MigrationUnderWay.TableName} ({MigrationUnderWay.Id}, {MigrationUnderWay.Migrator}) VALUES (@{MigrationUnderWay.Id}, @{MigrationUnderWay.Migrator})";
   const string DeleteTheMark = $"DELETE FROM {MigrationUnderWay.TableName}";

   readonly ISerializedDataDomainDatabase _database;

   internal SerializedDataRecord(ISerializedDataDomainDatabase database) => _database = database;

   ///<summary>What the database records, read on <paramref name="session"/>.</summary>
   internal static RecordedSerializedData Read(ICompzeDbConnection<DbCommand, DbDataReader> session) =>
      new(SerializedDataVersions.From(session.ReadRows(command => command.SetCommandText(SelectTheVersions), VersionOfARow)),
          session.ReadRows(command => command.SetCommandText(SelectTheMigrator), reader => reader.GetString(0)).SingleOrDefault());

   ///<summary>As <see cref="Read"/>, holding no thread while it reads.</summary>
   internal static async Task<RecordedSerializedData> ReadAsync(ICompzeDbConnection<DbCommand, DbDataReader> session, CancellationToken cancellationToken) =>
      new(SerializedDataVersions.From(await session.ReadRowsAsync(command => command.SetCommandText(SelectTheVersions), VersionOfARow, cancellationToken).caf()),
          (await session.ReadRowsAsync(command => command.SetCommandText(SelectTheMigrator), reader => reader.GetString(0), cancellationToken).caf()).SingleOrDefault());

   ///<summary>Whether a table of the database other than the record's own and the holder table of its process locks has a row: whether<br/>
   /// the database contains stored data.</summary>
   internal bool ContainsStoredData(ICompzeDbConnection<DbCommand, DbDataReader> session)
   {
      var tables = session.ReadRows(command => command.SetCommandText(_database.SelectTheTablesThatMayHoldStoredData), reader => reader.GetString(0));
      return tables.Count > 0 && AnswersYes(session.UseCommand(command => command.SetCommandText(SelectWhetherAnyHasARow(tables)).ExecuteScalar()));
   }

   ///<summary>As <see cref="ContainsStoredData"/>, holding no thread while it reads.</summary>
   internal async Task<bool> ContainsStoredDataAsync(ICompzeDbConnection<DbCommand, DbDataReader> session, CancellationToken cancellationToken)
   {
      var tables = await session.ReadRowsAsync(command => command.SetCommandText(_database.SelectTheTablesThatMayHoldStoredData), reader => reader.GetString(0), cancellationToken).caf();
      return tables.Count > 0 && AnswersYes(await session.UseCommandAsync(command => command.SetCommandText(SelectWhetherAnyHasARow(tables)).ExecuteScalarAsync(cancellationToken)).caf());
   }

   ///<summary>Records the version <paramref name="versions"/> gives each of <paramref name="assemblyNames"/>, which the database records no<br/>
   /// version of, and which are at a version above 0: in one statement.</summary>
   internal static void Insert(ICompzeDbConnection<DbCommand, DbDataReader> session, IReadOnlyList<string> assemblyNames, SerializedDataVersions versions) =>
      session.UseCommand(command => Inserting(command, assemblyNames, versions).ExecuteNonQuery());

   ///<summary>Records the version <paramref name="versions"/> gives each of <paramref name="assemblyNames"/>, in place of the one the database<br/>
   /// records, if any: an assembly at 0 is recorded by having no row.</summary>
   internal static async Task ReplaceAsync(ICompzeDbConnection<DbCommand, DbDataReader> session, IReadOnlyList<string> assemblyNames, SerializedDataVersions versions, CancellationToken cancellationToken)
   {
      await session.UseCommandAsync(command => Deleting(command, assemblyNames).ExecuteNonQueryAsync(cancellationToken)).caf();
      var aboveZero = assemblyNames.Where(versions.ByAssemblyName.ContainsKey).ToList();
      if(aboveZero.Count > 0) await session.UseCommandAsync(command => Inserting(command, aboveZero, versions).ExecuteNonQueryAsync(cancellationToken)).caf();
   }

   static DbCommand Inserting(DbCommand command, IReadOnlyList<string> assemblyNames, SerializedDataVersions versions)
   {
      Argument.Assert(assemblyNames.Count > 0);
      command.SetCommandText($"INSERT INTO {Versions.TableName} ({Versions.AssemblyName}, {Versions.Version}) VALUES " +
                             string.Join(", ", assemblyNames.Select((_, index) => $"(@{Versions.AssemblyName}{index}, @{Versions.Version}{index})")));
      foreach(var (assemblyName, index) in assemblyNames.Select((it, index) => (it, index)))
         command.WithParameter($"{Versions.AssemblyName}{index}", assemblyName)
                .WithParameter($"{Versions.Version}{index}", versions.ByAssemblyName[assemblyName]);
      return command;
   }

   static DbCommand Deleting(DbCommand command, IReadOnlyList<string> assemblyNames)
   {
      Argument.Assert(assemblyNames.Count > 0);
      command.SetCommandText($"DELETE FROM {Versions.TableName} WHERE {Versions.AssemblyName} IN (" +
                             string.Join(", ", assemblyNames.Select((_, index) => $"@{Versions.AssemblyName}{index}")) + ")");
      foreach(var (assemblyName, index) in assemblyNames.Select((it, index) => (it, index))) command.WithParameter($"{Versions.AssemblyName}{index}", assemblyName);
      return command;
   }

   ///<summary>Marks the database as being migrated by <paramref name="migrator"/>: which process, on which machine, and since when.</summary>
   internal static async Task MarkAsync(ICompzeDbConnection<DbCommand, DbDataReader> session, string migrator, CancellationToken cancellationToken) =>
      await session.UseCommandAsync(command => command.SetCommandText(InsertTheMark)
                                                      .WithParameter(MigrationUnderWay.Id, MigrationUnderWay.TheMarksId)
                                                      .WithParameter(MigrationUnderWay.Migrator, migrator.Length <= MigrationUnderWay.MigratorLength ? migrator : migrator[..MigrationUnderWay.MigratorLength])
                                                      .ExecuteNonQueryAsync(cancellationToken)).caf();

   ///<summary>Removes the mark that a migration is under way.</summary>
   internal static async Task UnmarkAsync(ICompzeDbConnection<DbCommand, DbDataReader> session, CancellationToken cancellationToken) =>
      await session.UseCommandAsync(command => command.SetCommandText(DeleteTheMark).ExecuteNonQueryAsync(cancellationToken)).caf();

   static KeyValuePair<string, int> VersionOfARow(DbDataReader reader) => KeyValuePair.Create(reader.GetString(0), reader.GetInt32(1));

   ///<summary>A query whose scalar is 1 when one of <paramref name="tables"/>, each named as a statement names it, has a row, else 0: one<br/>
   /// round trip, whose every <c>EXISTS</c> stops at a table's first row.</summary>
   static string SelectWhetherAnyHasARow(IReadOnlyList<string> tables) =>
      $"SELECT CASE WHEN {string.Join(" OR ", tables.Select(table => $"EXISTS (SELECT 1 FROM {table})"))} THEN 1 ELSE 0 END";

   static bool AnswersYes(object? scalar) => Convert.ToInt32(scalar, CultureInfo.InvariantCulture) == 1;
}

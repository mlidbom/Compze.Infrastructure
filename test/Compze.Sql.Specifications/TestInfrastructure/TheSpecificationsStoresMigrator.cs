using System.Data.Common;
using Compze.Internals.Serialization;
using Compze.Internals.Sql.Common.Commands;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Internals.Sql.SerializedData;
using Compze.Threading;
using Compze.TypeIdentifiers;
using TableName = Compze.Sql.Specifications.TestInfrastructure.TheSpecificationsStore;

namespace Compze.Sql.Specifications.TestInfrastructure;

///<summary>The <see cref="ISerializedDataStoreMigrator"/> of <see cref="TheSpecificationsStore"/>: takes the store's lock, refuses a row<br/>
/// of a type its container doesn't map, and rewrites each value, reading it at the versions the migration migrates from.</summary>
sealed class TheSpecificationsStoresMigrator : ISerializedDataStoreMigrator
{
   readonly ITypeMap _typeMap;
   readonly IDatabaseProcessLocks _processLocks;
   readonly List<(int? After, int Size)> _batchReads = [];

   internal IReadOnlyList<(int? After, int Size)> BatchReads => _batchReads;

   internal TheSpecificationsStoresMigrator(ITypeMap typeMap, IDatabaseProcessLocks processLocks)
   {
      _typeMap = typeMap;
      _processLocks = processLocks;
   }

   public string StoreName => "the specifications' store";

   public async Task<IAsyncDisposable> TakeExclusiveUseAsync(CancellationToken cancellationToken) =>
      await _processLocks.TryTakeAsync(TableName.LockName, "migrating the specifications' store", WaitTimeout.Zero, onLockLost: _ => {})
   ?? throw new InvalidOperationException($"The specifications' store is in use: its lock is held {await _processLocks.FindRecordedHolderAsync(TableName.LockName)}.");

   public Task VerifyStoredTypesAreMappedAsync(ISerializedDataMigration migration, CancellationToken cancellationToken) =>
      migration.ExecuteBatchAsync(async session =>
      {
         var typeIds = await session.ReadRowsAsync(command => command.SetCommandText($"SELECT DISTINCT TypeId FROM {TableName.TableName}"), reader => reader.GetString(0), cancellationToken);
         var unmapped = typeIds.Where(typeId => !_typeMap.TryGetId(typeId, out _)).ToList();
         if(unmapped.Count > 0) throw new InvalidOperationException($"The specifications' store has values of types the container doesn't map: {string.Join(", ", unmapped)}.");
      }, cancellationToken);

   public Task MigrateAsync(ISerializedDataMigration migration, CancellationToken cancellationToken)
   {
      var asStored = ICompzeSerializer.At(migration.SourceVersions, _typeMap);
      var asTheBuildWritesIt = ICompzeSerializer.For(_typeMap);
      var asRead = IStoredJson.At(migration.SourceVersions, _typeMap, isNoneType: _ => false);
      return migration.RewriteInBatchesAsync(
         prepareRead: PrepareRead,
         readRow: reader => (Id: reader.GetInt32(0), TypeId: reader.GetString(1), Json: reader.GetString(2)),
         keySelector: row => row.Id,
         prepareUpdate: (command, row) =>
         {
            var type = _typeMap.GetId(row.TypeId).Type;
            var rewritten = asTheBuildWritesIt.Serialize(asStored.Deserialize(type, row.Json)!, type);
            migration.VerifyRewrittenValue($"the value {row.Id}", type, row.Json, rewritten, asRead);
            command.SetCommandText($"UPDATE {TableName.TableName} SET Json = @Json WHERE Id = @Id")
                   .WithParameter("Json", rewritten)
                   .WithParameter("Id", row.Id);
         },
         cancellationToken);
   }

   void PrepareRead(DbCommand command, int? after, int size)
   {
      _batchReads.Add((after, size));
      var where = after is null ? "" : "WHERE Id > @After";
      var orderedRows = $"Id, TypeId, Json FROM {TableName.TableName} {where} ORDER BY Id";
      command.SetCommandText(EachSqlLayerTheoryAttribute.SqlLayer == SqlLayer.MsSql
                                ? $"SELECT TOP ({size}) {orderedRows}"
                                : $"SELECT {orderedRows} LIMIT {size}");
      if(after is {} key) command.WithParameter("After", key);
   }
}

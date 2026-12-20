using System.Diagnostics;
using System.Transactions;
using Compze.Contracts;
using Compze.Internals.Sql.Common._internal.Schema;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.SerializedData;
using Compze.Threading.Tasks;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>Migrates the serialized data of every store registered in its container, in the container's domain database: see<br/>
/// <see cref="ISerializedDataMigrator"/>, whose documentation says what a migration does, in which order, and when it refuses.</summary>
sealed class SerializedDataMigrator : ISerializedDataMigrator
{
   readonly SerializedDataVersionsCheck _check;
   readonly SerializedDataOfTheBuild _build;
   readonly IDomainDatabaseSchema _schema;
   readonly ISerializedDataDomainDatabase _database;
   readonly SerializedDataRecord _record;
   readonly IReadOnlyList<ISerializedDataStoreMigrator> _stores;
   readonly TimeProvider _clock;

   internal SerializedDataMigrator(SerializedDataVersionsCheck check, SerializedDataOfTheBuild build, IDomainDatabaseSchema schema, ISerializedDataDomainDatabase database,
                                   IEnumerable<ISerializedDataStoreMigrator> stores, TimeProvider clock)
   {
      _check = check;
      _build = build;
      _schema = schema;
      _database = database;
      _record = new SerializedDataRecord(database);
      _stores = [..stores];
      _clock = clock;
   }

   public async Task<SerializedDataVersions> GetDatabaseVersionsAsync(CancellationToken cancellationToken = default)
   {
      using var checkWaits = _check.WaitingWhileTheContainerMigrates();
      var session = await OpenTheMigrationsSessionAsync(cancellationToken).caf();
      await using var _ = session.caf();
      var recorded = await SerializedDataRecord.ReadAsync(session, cancellationToken).caf();
      recorded.AssertNoMigrationIsUnderWay();
      if(recorded.ComparedWith(_build).AreTheBuilds || await _record.ContainsStoredDataAsync(session, cancellationToken).caf()) return recorded.Versions;

      return SerializedDataVersions.From([..recorded.Versions.ByAssemblyName.Where(it => !_build.AssemblyNames.Contains(it.Key)), .._build.Versions.ByAssemblyName]);
   }

   public async Task<SerializedDataMigrationResult> MigrateAsync(CancellationToken cancellationToken = default)
   {
      State.Assert(Transaction.Current is null,
                   () => "A migration of a domain database's serialized data runs in database transactions of its own, which it begins and commits. Start it outside any transaction.");
      using var checkWaits = _check.WaitingWhileTheContainerMigrates();
      var session = await OpenTheMigrationsSessionAsync(cancellationToken).caf();
      await using var _ = session.caf();
      var recorded = await SerializedDataRecord.ReadAsync(session, cancellationToken).caf();
      recorded.AssertNoMigrationIsUnderWay();
      var versions = recorded.ComparedWith(_build);
      if(versions.AreTheBuilds) return NothingToMigrate();
      if(!await _record.ContainsStoredDataAsync(session, cancellationToken).caf())
      {
         await session.InATransactionAsync(() => SerializedDataRecord.RecordAsync(session, _build.AssemblyNames, _build.Versions, cancellationToken), cancellationToken).caf();
         return NothingToMigrate();
      }

      versions.AssertTheBuildCanMigrateTheDatabase();
      var migration = new SerializedDataMigration(versions.OfTheBuildsAssemblies, _build.Versions, session);
      var exclusiveUse = new HoldsOfTheStores();
      await using(exclusiveUse.caf())
      {
         foreach(var store in _stores) exclusiveUse.Add(await store.TakeExclusiveUseAsync(cancellationToken).caf());
         foreach(var store in _stores) await store.VerifyStoredTypesAreMappedAsync(migration, cancellationToken).caf();

         await session.InATransactionAsync(() => SerializedDataRecord.MarkAsync(session, ThisMigrator(), cancellationToken), cancellationToken).caf();
         foreach(var store in _stores)
         {
            migration.StoreBeingMigrated = store;
            await store.MigrateAsync(migration, cancellationToken).caf();
         }

         migration.StoreBeingMigrated = null;
         await session.InATransactionAsync(async () =>
         {
            await SerializedDataRecord.RecordAsync(session, _build.AssemblyNames, _build.Versions, cancellationToken).caf();
            await SerializedDataRecord.UnmarkAsync(session, cancellationToken).caf();
         }, cancellationToken).caf();
      }

      return new SerializedDataMigrationResult(migration.From, migration.To, migration.RewrittenValueCount);

      SerializedDataMigrationResult NothingToMigrate() => new(_build.Versions, _build.Versions, rewrittenValueCount: 0);
   }

   ///<summary>Has the database's schema created, and opens the session the migration runs on. The container's check waits meanwhile:<br/>
   /// see <see cref="SerializedDataVersionsCheck.WaitingWhileTheContainerMigrates"/>.</summary>
   async Task<MigrationSession> OpenTheMigrationsSessionAsync(CancellationToken cancellationToken)
   {
      _schema.EnsureSchemaInitialized();
      return await MigrationSession.OpenAsync(_database, cancellationToken).caf();
   }

   ///<summary>This migration as the mark names it: which process, on which machine, and since when.</summary>
   string ThisMigrator()
   {
      using var thisProcess = Process.GetCurrentProcess();
      return $"process {thisProcess.Id} ({thisProcess.ProcessName}) on {Environment.MachineName}, since {_clock.GetLocalNow():yyyy-MM-dd HH:mm:ss zzz}";
   }

   ///<summary>The holds of the stores' exclusive use, which its disposal releases, in the reverse of the order they were taken.</summary>
   sealed class HoldsOfTheStores : IAsyncDisposable
   {
      readonly Stack<IAsyncDisposable> _holds = new();

      internal void Add(IAsyncDisposable hold) => _holds.Push(hold);

      public async ValueTask DisposeAsync()
      {
         while(_holds.TryPop(out var hold)) await hold.DisposeAsync().caf();
      }
   }
}

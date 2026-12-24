using System.Diagnostics;
using System.Transactions;
using Compze.Internals.Contracts;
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
      //review: It has the schema created, which runs its statements, to read the record of a database that may not have its tables yet.
      using var checkWaits = _check.WaitingWhileTheContainerMigrates();
      var session = await OpenTheMigrationsSessionAsync(cancellationToken).caf();
      await using var _ = session.caf();
      var recorded = await ReadTheRecordAsync(session, cancellationToken).caf();
      return (await VersionsOfTheDatabaseAsync(session, recorded, cancellationToken).caf()).OfTheBuildsAssemblies;
   }

   public async Task<SerializedDataMigrationResult> MigrateAsync(CancellationToken cancellationToken = default)
   {
      State.Assert(Transaction.Current is null,
                   () => "A migration of a domain database's serialized data runs in database transactions of its own, which it begins and commits. Start it outside any transaction.");
      using var checkWaits = _check.WaitingWhileTheContainerMigrates();
      var session = await OpenTheMigrationsSessionAsync(cancellationToken).caf();
      await using var _ = session.caf();
      //review: It reads the record before the stores' exclusive use is taken: a container of an earlier build that starts meanwhile, and
      //   stores data, isn't seen. The design runs a migration with the application stopped.
      var recorded = await ReadTheRecordAsync(session, cancellationToken).caf();
      var versions = await VersionsOfTheDatabaseAsync(session, recorded, cancellationToken).caf();
      if(versions.AreTheBuilds)
      {
         if(recorded.UnrecordedOf(_build) is { Count: > 0 } unrecorded)
            await session.InATransactionAsync(() => SerializedDataRecord.ReplaceAsync(session, unrecorded, _build.Versions, cancellationToken), cancellationToken).caf();
         return new SerializedDataMigrationResult(_build.Versions, _build.Versions, rewrittenValueCount: 0);
      }

      versions.AssertTheBuildCanMigrateTheDatabase();
      var migration = new SerializedDataMigration(versions.OfTheBuildsAssemblies, _build.Versions, session);
      var exclusiveUse = new HoldsOfTheStores();
      await using(exclusiveUse.caf())
      {
         foreach(var store in _stores) exclusiveUse.Add(await store.TakeExclusiveUseAsync(cancellationToken).caf());
         foreach(var store in _stores) await store.VerifyStoredTypesAreMappedAsync(migration, cancellationToken).caf();

         await session.InATransactionAsync(() => SerializedDataRecord.MarkAsync(session, ThisMigrator(), cancellationToken), cancellationToken).caf();
         foreach(var store in _stores) await migration.MigrateAsync(store, cancellationToken).caf();

         await session.InATransactionAsync(async () =>
         {
            await SerializedDataRecord.ReplaceAsync(session, [.._build.AssemblyNames], _build.Versions, cancellationToken).caf();
            await SerializedDataRecord.UnmarkAsync(session, cancellationToken).caf();
         }, cancellationToken).caf();
      }

      return new SerializedDataMigrationResult(migration.SourceVersions, migration.TargetVersions, migration.RewrittenValueCount);
   }

   ///<summary>What the database records of its serialized data. Throws when a migration of it did not complete, and when it records an<br/>
   /// assembly that the build doesn't have: the build can then say nothing of what the database needs.</summary>
   async Task<RecordedSerializedData> ReadTheRecordAsync(MigrationSession session, CancellationToken cancellationToken)
   {
      var recorded = await SerializedDataRecord.ReadAsync(session, cancellationToken).caf();
      recorded.AssertNoMigrationIsUnderWay();
      recorded.AssertTheBuildHasEveryRecordedAssembly(_build);
      return recorded;
   }

   ///<summary>The versions the database is at of the assemblies the build declares. An assembly that the database records no version of<br/>
   /// is at the build's version if the database contains no stored data, and else at 0: the database is asked only when it records no<br/>
   /// version of an assembly the build declares above 0.</summary>
   async Task<DatabaseVersions> VersionsOfTheDatabaseAsync(MigrationSession session, RecordedSerializedData recorded, CancellationToken cancellationToken) =>
      recorded.ComparedWith(_build, unrecordedAreAtZero: recorded.UnrecordedOf(_build).Count > 0 && await _record.ContainsStoredDataAsync(session, cancellationToken).caf());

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

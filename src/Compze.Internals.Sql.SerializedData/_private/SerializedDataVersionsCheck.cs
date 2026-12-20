using Compze.Internals.Sql.Common._internal.Schema;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.Common.Connections;
using Compze.SerializedData;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>The check a container makes, as it first uses its domain database, that the database's serialized data is at the versions the<br/>
/// container's build declares of the assemblies it maps types of. It refuses a database that is behind the build, ahead of it, or marked<br/>
/// as being migrated, saying what to do.</summary>
///<remarks>A database whose record differs from the build, and that contains no stored data, is at the build's versions, which the check<br/>
/// records: a new database, one that a test database pool emptied, and one that has the record's rows and nothing else. In a database that<br/>
/// contains stored data, an assembly with no version recorded is at 0, as data stored before versions were recorded is.</remarks>
///<remarks>While <see cref="ISerializedDataMigrator"/> runs in its container, the check waits: the migration runs on databases that the<br/>
/// check would refuse. The container's first use of the database after that is checked, whatever the migrator did: after a migration that<br/>
/// failed, the check refuses the marked database.</remarks>
sealed class SerializedDataVersionsCheck : IFirstUseCheck
{
   readonly SerializedDataOfTheBuild _build;
   readonly SerializedDataRecord _record;
   int _migrationsUnderWay;

   internal SerializedDataVersionsCheck(SerializedDataOfTheBuild build, ISerializedDataDomainDatabase database)
   {
      _build = build;
      _record = new SerializedDataRecord(database);
   }

   ///<summary>Has the check wait until the returned scope is disposed: while the container's <see cref="ISerializedDataMigrator"/> runs.</summary>
   internal IDisposable WaitingWhileTheContainerMigrates()
   {
      Interlocked.Increment(ref _migrationsUnderWay);
      return new MigrationUnderWay(this);
   }

   public bool CanBeMadeNow => Volatile.Read(ref _migrationsUnderWay) == 0;

   public void Check(ICompzeDbConnection<DbCommand, DbDataReader> session)
   {
      var recorded = SerializedDataRecord.Read(session);
      recorded.AssertNoMigrationIsUnderWay();
      var versions = recorded.ComparedWith(_build);
      if(versions.AreTheBuilds) return;
      if(_record.ContainsStoredData(session)) throw versions.WhyAContainerRefusesTheDatabase();

      SerializedDataRecord.Record(session, _build.AssemblyNames, _build.Versions);
   }

   sealed class MigrationUnderWay(SerializedDataVersionsCheck check) : IDisposable
   {
      readonly SerializedDataVersionsCheck _check = check;
      int _disposed;

      public void Dispose()
      {
         if(Interlocked.Exchange(ref _disposed, 1) == 0) Interlocked.Decrement(ref _check._migrationsUnderWay);
      }
   }
}

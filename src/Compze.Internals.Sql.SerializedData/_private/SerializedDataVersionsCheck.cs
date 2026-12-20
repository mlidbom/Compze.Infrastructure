using Compze.Internals.Sql.Common._internal.Schema;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.Common.Connections;
using Compze.SerializedData;
using Compze.Threading.ResourceAccess;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>The check a container makes, as it first uses its domain database, that the database's serialized data is at the versions the<br/>
/// container's build declares of the assemblies it maps types of. It refuses a database that is behind the build, ahead of it, or marked<br/>
/// as being migrated, saying what to do.</summary>
///<remarks>An assembly that the database records a version of is at that version: a container of a build that declares another refuses<br/>
/// the database, whether or not it contains stored data. One that it records none of is at the build's version if the database contains<br/>
/// no stored data, as a new database and one that a test database pool emptied don't, and the check records it; else it is at 0, as data<br/>
/// stored before versions were recorded is.</remarks>
///<remarks>While <see cref="ISerializedDataMigrator"/> runs in its container, the check waits: the migration runs on databases that the<br/>
/// check would refuse. The container's first use of the database after that is checked, whatever the migrator did: after a migration that<br/>
/// failed, the check refuses the marked database.</remarks>
sealed class SerializedDataVersionsCheck : IFirstUseCheck
{
   readonly SerializedDataOfTheBuild _build;
   readonly SerializedDataRecord _record;
   readonly IThreadShared<MigrationsUnderWay> _migrations = IThreadShared.New(new MigrationsUnderWay());

   internal SerializedDataVersionsCheck(SerializedDataOfTheBuild build, ISerializedDataDomainDatabase database)
   {
      _build = build;
      _record = new SerializedDataRecord(database);
   }

   ///<summary>Has the check wait until the returned scope is disposed: while the container's <see cref="ISerializedDataMigrator"/> runs.</summary>
   internal IDisposable WaitingWhileTheContainerMigrates()
   {
      _migrations.Locked(it => it.Count++);
      return new MigrationScope(_migrations);
   }

   public bool CanBeMadeNow => _migrations.Locked(it => it.Count == 0);

   public string? WhyItRefusesTheDatabase(ICompzeDbConnection<DbCommand, DbDataReader> session)
   {
      var recorded = SerializedDataRecord.Read(session);
      if(recorded.WhyTheMarkRefusesTheDatabase is {} marked) return marked;

      var recordedVersions = recorded.ComparedWith(_build, unrecordedAreAtZero: false);
      if(!recordedVersions.AreTheBuilds) return recordedVersions.WhyAContainerRefusesTheDatabase();

      var unrecorded = recorded.UnrecordedOf(_build);
      if(unrecorded.Count == 0) return null;
      if(_record.ContainsStoredData(session)) return recorded.ComparedWith(_build, unrecordedAreAtZero: true).WhyAContainerRefusesTheDatabase();

      SerializedDataRecord.Insert(session, unrecorded, _build.Versions);
      return null;
   }

   ///<summary>How many of the container's migrator's calls run now.</summary>
   sealed class MigrationsUnderWay
   {
      internal int Count { get; set; }
   }

   sealed class MigrationScope(IThreadShared<MigrationsUnderWay> migrations) : IDisposable
   {
      readonly IThreadShared<MigrationsUnderWay> _migrations = migrations;

      public void Dispose() => _migrations.Locked(it => it.Count--);
   }
}

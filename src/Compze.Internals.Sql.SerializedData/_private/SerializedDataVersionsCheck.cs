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
///<remarks>The container of a migration is not checked: <see cref="ISerializedDataMigrator"/> suspends the check of its container before it<br/>
/// uses the database, since it runs on databases that the check would refuse.</remarks>
sealed class SerializedDataVersionsCheck : IFirstUseCheck
{
   readonly SerializedDataOfTheBuild _build;
   readonly SerializedDataRecord _record;
   volatile bool _suspendedForAMigration;

   internal SerializedDataVersionsCheck(SerializedDataOfTheBuild build, ISerializedDataDomainDatabase database)
   {
      _build = build;
      _record = new SerializedDataRecord(database);
   }

   ///<summary>Has the check pass every database from now on: this container migrates the database.</summary>
   internal void SuspendForAMigration() => _suspendedForAMigration = true;

   public void Check(ICompzeDbConnection<DbCommand, DbDataReader> session)
   {
      if(_suspendedForAMigration) return;

      var recorded = SerializedDataRecord.Read(session);
      recorded.AssertNoMigrationIsUnderWay();
      var versions = recorded.ComparedWith(_build);
      if(versions.AreTheBuilds) return;
      if(_record.ContainsStoredData(session)) throw versions.WhyAContainerRefusesTheDatabase();

      SerializedDataRecord.Record(session, _build.AssemblyNames, _build.Versions);
   }
}

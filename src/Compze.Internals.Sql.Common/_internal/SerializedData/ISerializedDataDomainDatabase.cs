namespace Compze.Internals.Sql.Common._internal.SerializedData;

///<summary>A container's domain database, as the record of its serialized data and a migration of that data use it: what each engine<br/>
/// does in its own way. Registered with the database's schema manager, whose schema includes the record's tables:<br/>
/// <see cref="SerializedDataRecordSchemaStrings"/>.</summary>
interface ISerializedDataDomainDatabase
{
   ///<summary>SQL that selects the name of each table of the database that may hold stored data, quoted as a statement names it: every<br/>
   /// table but the record's own and the holder table of the database's process locks.</summary>
   string SelectTheTablesThatMayHoldStoredData { get; }

   ///<summary>Opens a session to the database that no other user of its connection pools shares, for a migration to run on.</summary>
   Task<DbConnection> OpenASessionOfItsOwnAsync(CancellationToken cancellationToken);
}

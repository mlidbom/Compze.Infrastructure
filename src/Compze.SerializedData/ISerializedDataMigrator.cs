namespace Compze.SerializedData;

///<summary>Migrates the serialized data in a domain database to the versions that the application's build declares with<br/>
/// <see cref="SerializedDataVersionAttribute"/>. Resolved from a container that declares the database, the SQL layer of each store to<br/>
/// migrate, and the type mappings of every type that is stored in them. Each store's SQL layer registers it.</summary>
///<remarks>An administrator runs it, from a program of the application's own, when deploying a build that declares later versions:<br/>
/// with the application stopped, and after taking a backup of the database.</remarks>
///<remarks>The program resolves it and runs it before anything else uses the database through the container. A container refuses a<br/>
/// database that isn't at its build's versions as it first uses it, and a refusal holds for the container's lifetime. While the migrator<br/>
/// runs, nothing that uses the database through its container is checked, so the program runs the migrator alone; the container's<br/>
/// first use after that is checked. Once <see cref="MigrateAsync"/><br/>
/// returns, the database is at the build's versions, and the container can use it. After a migration that failed, it refuses the<br/>
/// database, as every container does.</remarks>
///<remarks>The container that runs the migration needs more than any one endpoint's container has: a domain database can be shared by<br/>
/// several endpoints, each with stored tessages of types that the others don't map.</remarks>
///<remarks><b>It refuses a database that records an assembly that the container's type map lacks,</b> before it changes anything: it can't<br/>
/// know whether the assembly is missing by mistake, was renamed or removed, or belongs to a later build that has used the database.<br/>
/// The <see cref="InvalidOperationException"/> names the assembly and says what to do in each case. So the deployment of a build that<br/>
/// renames or removes an assembly renames or removes its record in the database too.</remarks>
public interface ISerializedDataMigrator
{
   //review-naming: ISerializedDataMigrator, with GetDatabaseVersionsAsync and MigrateAsync.

   ///<summary>The version that the database's serialized data is at, of each assembly in the container's type map. A migration is required<br/>
   /// unless they equal the build's: <see cref="SerializedDataVersions.FromAssemblies"/> of the type map's assemblies.</summary>
   ///<remarks>Throws when the database records an assembly that the type map lacks, as <see cref="MigrateAsync"/> does, and when a<br/>
   /// migration of the database did not complete.</remarks>
   ///<remarks>A database with no record of an assembly's version is at the build's version of it if the database contains no stored data,<br/>
   /// and that version is recorded when a container first uses the database. If it contains stored data, which was then stored before<br/>
   /// versions were recorded, it is at version 0.</remarks>
   Task<SerializedDataVersions> GetDatabaseVersionsAsync(CancellationToken cancellationToken = default);

   ///<summary>Rewrites the serialized data of every store that the container declares, at the versions the build declares, and then<br/>
   /// records those versions. Does nothing when the database is already at those versions. It changes rows only, never the shape of a<br/>
   /// table.</summary>
   ///<remarks><b>It rewrites in batches,</b> each in a database transaction of its own, so that a database of any size can be migrated.<br/>
   /// Called inside a transaction of the caller's, it refuses to run.</remarks>
   ///<remarks><b>It marks the database as being migrated</b> before the first batch, and replaces the mark with the new versions after the<br/>
   /// last. No container uses a marked database. A migration that fails leaves the database partly migrated and marked: restore the<br/>
   /// backup, correct what the failure's message says, and run the migration again.</remarks>
   ///<remarks><b>It verifies every value it rewrites:</b> it reads the rewritten value, serializes it again, and compares the result with<br/>
   /// the stored value, member by member. A member whose value was lost fails the migration, with a message that says which member of<br/>
   /// which value.</remarks>
   ///<remarks><b>It fails before rewriting anything</b> when the database records an assembly that the container's type map lacks, when it is<br/>
   /// at a later version than the build declares, when it is at an earlier version than<br/>
   /// <see cref="SerializedDataVersionAttribute.MinimumSupportedVersion"/>, when a store's rows have a type that<br/>
   /// the container has no type mapping for, and when a lock that a store's users take is held, as an endpoint's process lock is while<br/>
   /// the endpoint runs.</remarks>
   ///<remarks>It migrates the stores that the container declares, and no others: a store that is left out stays as it was, and its<br/>
   /// rows then fail to read.</remarks>
   Task<SerializedDataMigrationResult> MigrateAsync(CancellationToken cancellationToken = default);
}

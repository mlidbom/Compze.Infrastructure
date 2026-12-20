using Compze.Internals.Sql.SerializedData.Wiring;
using Compze.SerializedData;

namespace Compze.Internals.Sql.SerializedData;

///<summary>Migrates the serialized data of one store in a domain database, such as the tevent store, the document db, the memory image<br/>
/// state store, or the inboxes and outboxes of the database's endpoints. <see cref="ISerializedDataMigrator"/> runs the migrator of<br/>
/// every store that its container declares.</summary>
///<remarks>Each store's SQL layer registers its migrator where it registers its schema, with<br/>
/// <see cref="SerializedDataStoreRegistrar.SerializedDataStore"/>.</remarks>
public interface ISerializedDataStoreMigrator
{
   //review-naming: ISerializedDataStoreMigrator, with StoreName, TakeExclusiveUseAsync, VerifyStoredTypesAreMappedAsync and MigrateAsync.

   ///<summary>The name that messages identify the store by, such as <c>the tevent store</c>.</summary>
   string StoreName { get; }

   ///<summary>Takes the locks that the store's users take, such as the process lock of each endpoint registered in the database, and<br/>
   /// returns a hold whose disposal releases them. Fails immediately, with a message that says which process holds a lock, if one is held.</summary>
   ///<remarks>Called for every store before any store rewrites anything, so that an endpoint that was not stopped fails the migration<br/>
   /// before it has changed the database.</remarks>
   Task<IAsyncDisposable> TakeExclusiveUseAsync(CancellationToken cancellationToken);

   ///<summary>Fails if the store has a row whose type the container has no type mapping for, with a message that says which type.<br/>
   /// Called for every store before any store rewrites anything.</summary>
   Task VerifyStoredTypesAreMappedAsync(ISerializedDataMigration migration, CancellationToken cancellationToken);

   ///<summary>Rewrites every value that the store has in the database: reads it with a serializer at <see cref="ISerializedDataMigration.From"/>,<br/>
   /// writes it with the store's own serializer, which serializes at <see cref="ISerializedDataMigration.To"/>, and reports each rewritten<br/>
   /// value to <see cref="ISerializedDataMigration.VerifyRewrittenValue"/>. It rewrites in batches, each run by<br/>
   /// <see cref="ISerializedDataMigration.ExecuteBatchAsync"/>.</summary>
   ///<remarks>It changes rows only, never the shape of a table.</remarks>
   Task MigrateAsync(ISerializedDataMigration migration, CancellationToken cancellationToken);
}

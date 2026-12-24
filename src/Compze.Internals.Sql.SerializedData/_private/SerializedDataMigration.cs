using Compze.Internals.Contracts;
using Compze.Internals.Serialization;
using Compze.Internals.Sql.Common.Connections;
using Compze.SerializedData;
using Compze.Threading.Tasks;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>One run of <see cref="ISerializedDataMigrator.MigrateAsync"/>, as each store's migrator takes part in it: the versions it<br/>
/// migrates from and to, its session, and the count of the values it has verified.</summary>
sealed class SerializedDataMigration : ISerializedDataMigration
{
   readonly MigrationSession _session;

   ///<summary>The store whose migrator runs now, which a failure names: null between stores.</summary>
   ISerializedDataStoreMigrator? _storeBeingMigrated;
   long _rewrittenValueCount;

   internal SerializedDataMigration(SerializedDataVersions sourceVersions, SerializedDataVersions targetVersions, MigrationSession session)
   {
      SourceVersions = sourceVersions;
      TargetVersions = targetVersions;
      _session = session;
   }

   public SerializedDataVersions SourceVersions { get; }
   public SerializedDataVersions TargetVersions { get; }

   ///<summary>Runs <paramref name="store"/>'s migrator in this migration.</summary>
   internal async Task MigrateAsync(ISerializedDataStoreMigrator store, CancellationToken cancellationToken)
   {
      _storeBeingMigrated = store;
      try
      {
         await store.MigrateAsync(this, cancellationToken).caf();
      }
      finally
      {
         _storeBeingMigrated = null;
      }
   }

   ///<summary>The number of rewritten values verified so far.</summary>
   internal long RewrittenValueCount => Interlocked.Read(ref _rewrittenValueCount);

   public Task ExecuteBatchAsync(Func<ICompzeDbConnection<DbCommand, DbDataReader>, Task> batch, CancellationToken cancellationToken) =>
      _session.InATransactionAsync(() => batch(_session), cancellationToken);

   public void VerifyRewrittenValue(string description, Type declaredType, string stored, string rewritten, IStoredJson asRead)
   {
      State.Assert(_storeBeingMigrated is not null, () => $"{nameof(VerifyRewrittenValue)} verifies a value that a store's {nameof(ISerializedDataStoreMigrator.MigrateAsync)} rewrote: it is called while that runs.");
      var losses = asRead.DescribeLosses(declaredType, stored, rewritten);
      if(losses.Count > 0)
         throw new InvalidOperationException(
            $"The migration of {_storeBeingMigrated!.StoreName} lost data of {description}, a {declaredType.FullName}:{Environment.NewLine}" +
            $"{string.Join(Environment.NewLine, losses)}{Environment.NewLine}" +
            "The domain database is partly migrated, and marked as being migrated. Restore the backup taken before the migration, correct the " +
            "declarations of the type's changes, or the store's migrator, and run the migration again.");

      Interlocked.Increment(ref _rewrittenValueCount);
   }
}

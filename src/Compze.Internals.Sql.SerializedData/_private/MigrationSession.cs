using Compze.Internals.Contracts;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.Common.Connections;
using Compze.Threading.Tasks;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>The database session a migration of a domain database's serialized data runs on, which no one else uses meanwhile: a session<br/>
/// of its own, on which it runs its work in database transactions of their own, one at a time. A command it creates takes part in the<br/>
/// transaction that is open as it is created.</summary>
sealed class MigrationSession : ICompzeDbConnection<DbCommand, DbDataReader>, IAsyncDisposable
{
   readonly DbConnection _connection;
   DbTransaction? _transaction;

   MigrationSession(DbConnection connection) => _connection = connection;

   ///<summary>Opens a session of its own to <paramref name="database"/>.</summary>
   internal static async Task<MigrationSession> OpenAsync(ISerializedDataDomainDatabase database, CancellationToken cancellationToken) =>
      new(await database.OpenASessionOfItsOwnAsync(cancellationToken).caf());

   public DbCommand CreateCommand()
   {
      var command = _connection.CreateCommand();
      command.Transaction = _transaction;
      return command;
   }

   ///<summary>Runs <paramref name="work"/> in a database transaction of its own: commits it when <paramref name="work"/> returns, and rolls<br/>
   /// it back when it throws.</summary>
   internal async Task InATransactionAsync(Func<Task> work, CancellationToken cancellationToken)
   {
      State.Assert(_transaction is null, () => "A migration's session runs one transaction at a time: a batch runs no other batch.");
      var transaction = await _connection.BeginTransactionAsync(cancellationToken).caf();
      await using var _ = transaction.caf();
      _transaction = transaction;
      try
      {
         await work().caf();
         await transaction.CommitAsync(cancellationToken).caf();
      }
      finally
      {
         _transaction = null;
      }
   }

   public ValueTask DisposeAsync() => _connection.DisposeAsync();
}

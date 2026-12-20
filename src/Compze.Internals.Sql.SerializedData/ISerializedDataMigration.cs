using Compze.Contracts;
using Compze.Internals.Serialization;
using Compze.Internals.Sql.Common.Connections;
using Compze.SerializedData;
using Compze.Threading.Tasks;

namespace Compze.Internals.Sql.SerializedData;

///<summary>One migration of a domain database, as each <see cref="ISerializedDataStoreMigrator"/> takes part in it.</summary>
public interface ISerializedDataMigration
{
   //review-naming: ISerializedDataMigration, with From, To, ExecuteBatchAsync and VerifyRewrittenValue.

   ///<summary>The versions that the database is at, and its stored values are read at.</summary>
   SerializedDataVersions From { get; }

   ///<summary>The versions that the build declares, and the stored values are rewritten at.</summary>
   SerializedDataVersions To { get; }

   ///<summary>Runs <paramref name="batch"/> on the migration's database session, in a database transaction of its own: commits it when<br/>
   /// <paramref name="batch"/> returns, and rolls it back when it throws. Every command that <paramref name="batch"/> creates on the<br/>
   /// connection it is given takes part in that transaction.</summary>
   ///<remarks>Use this for a single operation such as checking that every stored type is mapped. To rewrite a table, use<br/>
   /// <see cref="RewriteInBatchesAsync{TKey,TRow}"/>.</remarks>
   ///<remarks>The connection is the migration's for as long as <paramref name="batch"/> runs, and no longer. Its command is a<br/>
   /// <see cref="DbCommand"/>: cast it to the driver's own, such as <c>NpgsqlCommand</c>, where the driver's parameter types are needed.</remarks>
   Task ExecuteBatchAsync(Func<ICompzeDbConnection<DbCommand, DbDataReader>, Task> batch, CancellationToken cancellationToken);

   ///<summary>Rewrites a table in key order. Each batch reads and rewrites up to 1,000 rows on the same connection in one<br/>
   /// transaction through <see cref="ExecuteBatchAsync"/>. A failure rolls back that batch. Earlier batches stay committed.</summary>
   ///<typeparam name="TKey">The table's key as a value type, so null always means the first batch. Use a tuple for a compound key,<br/>
   /// or a one-element <see cref="ValueTuple{T1}"/> for a single reference-type column, such as <c>ValueTuple&lt;string&gt;</c>.</typeparam>
   ///<typeparam name="TRow">What <paramref name="readRow"/> reads of one row, including its key.</typeparam>
   ///<param name="prepareRead">Given a command, the last key of the preceding batch (null for the first batch) and the batch size,<br/>
   /// set up the command to select the next batch of rows strictly after that key in ascending key order. Select a full batch<br/>
   /// unless fewer rows remain. A short or empty batch ends the rewrite.</param>
   ///<param name="readRow">Read the current row of the result.</param>
   ///<param name="keyOf">The unique, stable key of a row by which <paramref name="prepareRead"/> orders the rows.</param>
   ///<param name="prepareUpdate">Given a command and one row, rewrite its values, report each to <see cref="VerifyRewrittenValue"/><br/>
   /// and set up the command to update that row without changing its key. The migration executes the command.</param>
   ///<param name="cancellationToken">Cancels the reads and updates and the transactions they run in.</param>
   async Task RewriteInBatchesAsync<TKey, TRow>(Action<DbCommand, TKey?, int> prepareRead,
                                                Func<DbDataReader, TRow> readRow,
                                                Func<TRow, TKey> keyOf,
                                                Action<DbCommand, TRow> prepareUpdate,
                                                CancellationToken cancellationToken) where TKey : struct
   {
      Argument.NotNull(prepareRead);
      Argument.NotNull(readRow);
      Argument.NotNull(keyOf);
      Argument.NotNull(prepareUpdate);

      const int rowsPerBatch = 1000;
      TKey? nextBatchAfter = null;
      do
      {
         await ExecuteBatchAsync(RewriteNextBatchAsync, cancellationToken).caf();
      } while(nextBatchAfter.HasValue);

      async Task RewriteNextBatchAsync(ICompzeDbConnection<DbCommand, DbDataReader> session)
      {
         var after = nextBatchAfter;
         var rows = await session.ReadRowsAsync(command => prepareRead(command, after, rowsPerBatch), readRow, cancellationToken).caf();
         State.Assert(rows.Count <= rowsPerBatch, () => $"The read returned {rows.Count} rows for a batch of at most {rowsPerBatch}.");
         nextBatchAfter = rows.Count == rowsPerBatch ? keyOf(rows[^1]) : null;
         State.Assert(nextBatchAfter is null || !Nullable.Equals(nextBatchAfter, after), () => $"The read returned another full batch ending at the same key {after}.");

         foreach(var row in rows)
            await session.UseCommandAsync(command =>
            {
               prepareUpdate(command, row);
               return command.ExecuteNonQueryAsync(cancellationToken);
            }).caf();
      }
   }

   ///<summary>Verifies that <paramref name="rewritten"/>, a value of a <paramref name="declaredType"/> that the store rewrote, lost nothing of<br/>
   /// <paramref name="stored"/>: <paramref name="asRead"/> compares them member by member, as the store read the stored value. Fails the<br/>
   /// migration for a member whose value was lost, with a message that says which member of <paramref name="description"/>.</summary>
   ///<param name="description">The rewritten value, as the message of a failure names it, such as <c>the snapshot of taggregate 42</c>.</param>
   ///<param name="declaredType">The type the value is stored as.</param>
   ///<param name="stored">The value's JSON as it was stored.</param>
   ///<param name="rewritten">The value's JSON as the store rewrote it.</param>
   ///<param name="asRead">The stored JSON as the store read it: <see cref="IStoredJson.At"/> at <see cref="From"/>, or<br/>
   /// <see cref="IStoredJson.SkippingUnknownMembersAt"/> for a value read skipping the members its type doesn't have, as an endpoint's<br/>
   /// inbox reads a tevent that another endpoint published.</param>
   ///<remarks>Member order, formatting, members stored as null, renamed members under their new names and removed members are no loss.</remarks>
   void VerifyRewrittenValue(string description, Type declaredType, string stored, string rewritten, IStoredJson asRead);
}

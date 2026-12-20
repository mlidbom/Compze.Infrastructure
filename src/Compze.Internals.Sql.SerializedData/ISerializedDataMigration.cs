using Compze.Internals.Serialization;
using Compze.Internals.Sql.Common.Connections;
using Compze.SerializedData;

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
   ///<remarks>A store's migrator rewrites its rows in batches, each run by a call of this. A batch reads the next rows by the table's key,<br/>
   /// those after the last key of the batch before, rewrites each row's value, reports it to <see cref="VerifyRewrittenValue"/>, and updates<br/>
   /// the row. A batch of about a thousand rows keeps each transaction short, and the locks it holds few, however many rows the store has.</remarks>
   ///<remarks>The connection is the migration's for as long as <paramref name="batch"/> runs, and no longer. Its command is a<br/>
   /// <see cref="DbCommand"/>: cast it to the driver's own, such as <c>NpgsqlCommand</c>, where the driver's parameter types are needed.</remarks>
   Task ExecuteBatchAsync(Func<ICompzeDbConnection<DbCommand, DbDataReader>, Task> batch, CancellationToken cancellationToken);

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

using Compze.Internals.Sql.Common._internal.ProcessLocks;
using Compze.Threading;

namespace Compze.Internals.Sql.Common.ProcessLocks;

///<summary>Locks that give one holder at a time exclusive access to a resource in a database, across processes and<br/>
/// machines. Each lock has a distinct key within the database.</summary>
///<remarks>A dedicated database session holds each lock until it releases the lock or the server detects that the<br/>
/// session has ended. A pause in the process does not expire the lock. Locks are non-reentrant even within a process.</remarks>
///<remarks>Each holder records its details in <see cref="DatabaseProcessLockHolderSchemaStrings.TableName"/>.<br/>
/// The record survives release. Use <see cref="FindRecordedHolder"/> for diagnostics after a rejected attempt.</remarks>
public interface IDatabaseProcessLocks
{
   ///<summary>Tries to take <paramref name="lockName"/> for <paramref name="purpose"/> outside any ambient transaction.<br/>
   /// Dispose the returned hold to release the lock. Returns null on rejection after <paramref name="waitTimeout"/>.<br/>
   /// Use <see cref="WaitTimeout.Zero"/> for a single attempt.</summary>
   ///<remarks>After recording this process as the holder, invokes <paramref name="onTaken"/> if supplied, on the same<br/>
   /// session before returning the hold. This allows holders to publish ownership in the order the server grants the lock.<br/>
   /// <paramref name="onLockLost"/> reports a session failure while the process still owns the hold. Another process<br/>
   /// may then acquire the lock.</remarks>
   IDatabaseProcessLockHold? TryTake(string lockName, string purpose, WaitTimeout waitTimeout, Action<Exception> onLockLost, Action<DbConnection>? onTaken);

   ///<summary>As <see cref="TryTake"/>, without blocking a thread while waiting.</summary>
   Task<IDatabaseProcessLockHold?> TryTakeAsync(string lockName, string purpose, WaitTimeout waitTimeout, Action<Exception> onLockLost);

   ///<summary>As <see cref="TryTakeAsync"/>, but requests a handover if another session holds the lock.<br/>
   /// Returns a <see cref="HandoverTakeOutcome"/> on success or rejection. <paramref name="cancellationToken"/> cancels the wait.</summary>
   ///<remarks>The requester holds a separate request lock that the holder can poll with <see cref="FindHandoverRequesterAsync"/>.<br/>
   /// Only one process at a time can request a handover of a given lock. Waiting for an earlier request to end and<br/>
   /// waiting for the holder to release the lock share one <paramref name="waitTimeout"/>.</remarks>
   ///<remarks>A keepalive protects the request session from idle timeouts. The request ends even on cancellation or failure.<br/>
   /// Before returning a hold, the server must confirm release of the request lock so the new holder cannot detect its own<br/>
   /// request. If the request session fails or release fails, this method discards any newly acquired session and throws.</remarks>
   Task<HandoverTakeOutcome> TryTakeWithHandoverAsync(string lockName, string purpose, WaitTimeout waitTimeout, Action<Exception> onLockLost, CancellationToken cancellationToken);

   ///<summary>Returns the purpose, process, machine and start time of a handover request for <paramref name="lockName"/>,<br/>
   /// or null when no request is pending. If the requester has no record yet, returns a description of that condition.<br/>
   /// Polling takes neither lock. <paramref name="cancellationToken"/> cancels opening the connection and running the commands.</summary>
   Task<string?> FindHandoverRequesterAsync(string lockName, CancellationToken cancellationToken);

   ///<summary>Tries to take <paramref name="lockName"/> for <paramref name="purpose"/>, runs <paramref name="work"/> on the<br/>
   /// session holding the lock, then releases the lock. Returns true if the work ran or false if the attempt was rejected<br/>
   /// after <paramref name="waitTimeout"/>. <paramref name="cancellationToken"/> cancels the wait.</summary>
   ///<remarks>The session is reserved for <paramref name="work"/> and runs no keepalive. It does not enlist in the ambient<br/>
   /// transaction. The work can start its own transaction. If the session ends, the work loses its connection and the server<br/>
   /// releases the lock. If the work throws, the session is discarded and the exception propagates.</remarks>
   Task<bool> TryRunWithLockHeldAsync(string lockName, string purpose, WaitTimeout waitTimeout, Func<DbConnection, Task> work, CancellationToken cancellationToken);

   ///<summary>Returns the last recorded holder of <paramref name="lockName"/>, including its purpose, process, machine<br/>
   /// and start time, or null if there is no record. The record can be absent while the holder is writing it or after<br/>
   /// the database was emptied. A record can outlive the lock and does not establish that it is still held.</summary>
   string? FindRecordedHolder(string lockName);

   ///<summary>As <see cref="FindRecordedHolder"/>, without blocking a thread while reading.</summary>
   Task<string?> FindRecordedHolderAsync(string lockName);

   ///<summary>Describes the database and server for diagnostics, for example <c>Orders on server DBSERVER1</c>.<br/>
   /// Omits the rest of the connection string, including credentials.</summary>
   string GetDatabaseDescription();

   ///<summary>As <see cref="GetDatabaseDescription"/>, without blocking a thread while opening the connection.</summary>
   Task<string> GetDatabaseDescriptionAsync();
}

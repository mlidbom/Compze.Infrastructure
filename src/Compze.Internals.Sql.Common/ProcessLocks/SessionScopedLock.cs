using Compze.Internals.TransactionsBX;
using Compze.Internals.Sql.Common.Connections;
using Compze.Threading;

namespace Compze.Internals.Sql.Common.ProcessLocks;

///<summary>A database lock held by a session until it releases the lock or ends. Supply the take and release commands to<br/>
/// <c>IMsSqlConnectionPool.CreateSessionScopedLock</c>, <c>IMySqlConnectionPool.CreateSessionScopedLock</c> or<br/>
/// <c>IPgSqlConnectionPool.CreateSessionScopedLock</c>. <see cref="RunWithLockHeld{TResult}"/> runs the work on the session holding the lock.</summary>
///<remarks>Threads sharing this instance take turns before opening a session. Waiting for a turn times out after<br/>
/// <see cref="LockTimeout.Default"/> (two minutes). The take command determines how long to wait for the lock on the server.<br/>
/// A successful call releases the lock before returning the session to the driver's pool. If taking the lock, doing the work or<br/>
/// releasing the lock throws, the session is discarded. If the work throws, the caller gets its exception and the release command is skipped.<br/>
/// The server releases any remaining lock when it notices the disconnect. Allow for that delay when taking the lock.</remarks>
public sealed class SessionScopedLock<TConnection> where TConnection : IPoolableConnection
{
   readonly Func<TConnection> _newSession;
   readonly Action<TConnection> _takeLock;
   readonly Action<TConnection> _releaseLock;
   readonly IMonitor _monitor = IMonitor.New();

   ///<summary>The lock that <paramref name="takeLock"/> takes, and <paramref name="releaseLock"/> releases, on a connection that<br/>
   /// <paramref name="newSession"/> makes, from a dedicated driver pool.</summary>
   internal SessionScopedLock(Func<TConnection> newSession, Action<TConnection> takeLock, Action<TConnection> releaseLock)
   {
      _newSession = newSession;
      _takeLock = takeLock;
      _releaseLock = releaseLock;
   }

   ///<summary>Runs <paramref name="work"/> on the session that holds the lock, outside any ambient transaction, and returns its result<br/>
   /// once the lock has been released. Finish all work synchronously and leave the session open for the release command.</summary>
   ///<remarks>The lock keeps others out. It doesn't make the commands of <paramref name="work"/> commit together: if the process is killed<br/>
   /// between two of them, what the first wrote stays. Write rows that must be stored together in one statement, or in one command whose<br/>
   /// SQL begins and commits a transaction.</remarks>
   public TResult RunWithLockHeld<TResult>(Func<TConnection, TResult> work) =>
      _monitor.Locked(() => TransactionScopeBX.SuppressAmbient(() =>
      {
         var session = _newSession();
         var lockReleased = false;
         try
         {
            session.Open();
            _takeLock(session);
            var result = work(session);
            _releaseLock(session);
            lockReleased = true;
            return result;
         }
         finally
         {
            if(lockReleased) session.Dispose();
            else session.DiscardSession();
         }
      }));

   ///<summary>As <see cref="RunWithLockHeld{TResult}"/>, for <paramref name="work"/> that returns nothing.</summary>
   public void RunWithLockHeld(Action<TConnection> work) => RunWithLockHeld(work.ToFunc());
}

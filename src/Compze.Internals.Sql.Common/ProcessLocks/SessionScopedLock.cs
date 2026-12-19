using Compze.Internals.Sql.Common._private.SystemBX.TransactionsBX;
using Compze.Internals.Sql.Common.Connections;
using Compze.Threading;

namespace Compze.Internals.Sql.Common.ProcessLocks;

///<summary>A database lock held by a session until it releases the lock or ends. Create it through the SQL layer's connection pool,<br/>
/// supplying the commands that take and release the lock. <see cref="Holding{TResult}"/> runs the work on the session holding it.</summary>
///<remarks>Threads sharing this instance take turns before opening a session. The database server coordinates separate instances.<br/>
/// A successful call releases the lock before returning the session to the driver's pool. If taking the lock, doing the work or<br/>
/// releasing the lock throws, the session is discarded. When the work fails, no release command can replace its exception.<br/>
/// The server releases any remaining lock when it notices the disconnect. Allow for that delay when taking the lock.</remarks>
public sealed class SessionScopedLock<TConnection> where TConnection : IPoolableConnection
{
   readonly Func<TConnection> _newSession;
   readonly Action<TConnection> _takeTheLock;
   readonly Action<TConnection> _releaseTheLock;
   readonly IMonitor _turnsOfThisProcess = IMonitor.New();

   ///<summary>The lock that <paramref name="takeTheLock"/> takes, and <paramref name="releaseTheLock"/> releases, on a connection that<br/>
   /// <paramref name="newSession"/> makes, from a driver pool that the lock's sessions have to themselves.</summary>
   internal SessionScopedLock(Func<TConnection> newSession, Action<TConnection> takeTheLock, Action<TConnection> releaseTheLock)
   {
      _newSession = newSession;
      _takeTheLock = takeTheLock;
      _releaseTheLock = releaseTheLock;
   }

   ///<summary>Runs <paramref name="work"/> on the session that holds the lock, outside any ambient transaction, and returns its result<br/>
   /// once the lock has been released. Finish all work synchronously and leave the session open for the release command.</summary>
   public TResult Holding<TResult>(Func<TConnection, TResult> work) =>
      _turnsOfThisProcess.Locked(() => TransactionScopeBX.SuppressAmbient(() =>
      {
         var session = _newSession();
         var holdsNoLock = false;
         try
         {
            session.Open();
            _takeTheLock(session);
            var result = work(session);
            _releaseTheLock(session);
            holdsNoLock = true;
            return result;
         }
         finally
         {
            if(holdsNoLock) session.Dispose();
            else session.ThrowAwayItsSession();
         }
      }));

   ///<summary>As <see cref="Holding{TResult}"/>, for <paramref name="work"/> that returns nothing.</summary>
   public void Holding(Action<TConnection> work) => Holding(work.ToFunc());
}

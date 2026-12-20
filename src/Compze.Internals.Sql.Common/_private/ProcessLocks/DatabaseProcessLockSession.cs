using System.Data;
using Compze.Internals.Logging;
using Compze.Internals.Sql.Common.Commands;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Threading.Tasks;

namespace Compze.Internals.Sql.Common._private.ProcessLocks;

///<summary>Holds a database process lock for the lifetime of a dedicated database session. Disposal releases the<br/>
/// lock explicitly before returning the session to its pool.</summary>
///<remarks>Every <see cref="KeepaliveInterval"/> a ping prevents idle timeouts and detects a lost session. The container's<br/>
/// <see cref="TimeProvider"/> also lets specifications trigger a ping. On failure <see cref="_onLockLost"/> reports that<br/>
/// another process may now acquire the lock. A failed keepalive or release requires discarding the session because the<br/>
/// server may still hold the lock.</remarks>
///<remarks>Disposal rejects a connection already closed by the caller, for example when a test pool is disposed before<br/>
/// the lock. When the driver discovers during release that the server ended the session, the server has already released<br/>
/// the lock. That failure is logged and the session is discarded.</remarks>
sealed class DatabaseProcessLockSession : IDatabaseProcessLockHold
{
   ///<summary>Well inside every common window for reaping idle sessions (cloud database gateways commonly reap at several minutes), and the<br/>
   /// longest it takes to find the session dead. No correctness rides on it: a paused holder keeps its session, and so its lock.</summary>
   static readonly TimeSpan KeepaliveInterval = TimeSpan.FromSeconds(30);

   readonly DbConnection _session;
   readonly string _lockName;
   readonly Action<DbCommand> _configureReleaseCommand;
   readonly Action _discardSession;
   readonly Action<Exception> _onLockLost;
   readonly Func<Exception, bool> _isCommandCancellation;
   readonly TimeProvider _clock;
   readonly CancellationTokenSource _release = new();
   readonly Task _keepaliveLoop;
   bool _lockLost;
   int _disposed;

   ///<summary>Starts the keepalive on <paramref name="session"/> and calls <paramref name="onLockLost"/> if it fails.<br/>
   /// <paramref name="configureReleaseCommand"/> prepares the release of <paramref name="lockName"/>.<br/>
   /// <paramref name="discardSession"/> ends a session that cannot safely return to the pool.</summary>
   internal DatabaseProcessLockSession(DbConnection session, string lockName, Action<DbCommand> configureReleaseCommand, Action discardSession, Func<Exception, bool> isCommandCancellation, Action<Exception> onLockLost, TimeProvider clock)
   {
      _session = session;
      _lockName = lockName;
      _configureReleaseCommand = configureReleaseCommand;
      _discardSession = discardSession;
      _onLockLost = onLockLost;
      _isCommandCancellation = isCommandCancellation;
      _clock = clock;
      _keepaliveLoop = Task.RunOnThreadPoolAsync(KeepTheSessionAliveUntilReleasedAsync);
   }

   async Task KeepTheSessionAliveUntilReleasedAsync()
   {
      while(true)
      {
         await Task.Delay(KeepaliveInterval, _clock, _release.Token).caf(ConfigureAwaitOptions.SuppressThrowing);
         if(_release.IsCancellationRequested)
            return;

         try
         {
            var ping = _session.CreateCommand();
            await using var _ = ping.caf();
            ping.SetCommandText("SELECT 1");
            await ping.ExecuteScalarAsync(_release.Token).caf();
         }
         catch(OperationCanceledException) when(_release.IsCancellationRequested) { return; }
         catch(Exception failure) when(_release.IsCancellationRequested && _isCommandCancellation(failure)) { return; }
#pragma warning disable CA1031 // Any failure means the session's health is unknown, so the lock must be presumed lost; the report is loud, never swallowed.
         catch(Exception sessionDeath)
#pragma warning restore CA1031
         {
            _lockLost = true;
            _onLockLost(sessionDeath);
            return;
         }
      }
   }

   public async ValueTask DisposeAsync()
   {
      if(!IsTheFirstDisposal()) return;
      var released = false;
      try
      {
         using var releaseSignal = _release;
         await _release.CancelAsync().caf();
         await _keepaliveLoop.caf();
         if(_lockLost) return;
         ThrowIfSomethingElseClosedTheSession();
         try
         {
            //After the keepalive loop has stopped, so that the release has the session to itself.
            var release = _session.CreateCommand();
            await using(release.caf())
            {
               _configureReleaseCommand(release);
               await release.ExecuteNonQueryAsync().caf();
            }
         }
         catch(DbException failure) when(TheReleaseFoundTheSessionEnded(failure)) { return; }

         released = true;
      }
      finally
      {
         if(released) await _session.DisposeAsync().caf();
         else _discardSession();
      }
   }

   bool IsTheFirstDisposal() => Interlocked.Exchange(ref _disposed, 1) == 0;

   ///<summary>Whether <paramref name="failure"/>, of the release, is the driver finding that the database server had ended the session, as an<br/>
   /// administrator or a server going down does: the driver then closes the connection, which was open as the release began. The lock ended<br/>
   /// with the session, so there is nothing left to release, and the failure is only logged.</summary>
   bool TheReleaseFoundTheSessionEnded(DbException failure)
   {
      if(_session.State == ConnectionState.Open) return false;
      this.Log().Warning(failure, $"The database session that held the database process lock \"{_lockName}\" had ended before its hold released the lock, "
                                + "as when the database server ends it: the lock ended with the session, at some moment since the session's last keepalive.");
      return true;
   }

   void ThrowIfSomethingElseClosedTheSession()
   {
      if(_session.State == ConnectionState.Open) return;
      throw new InvalidOperationException(
         $"The database session that held the database process lock \"{_lockName}\" was closed before its hold released the lock, by something else, "
       + "which released the lock while its holder still held it: something that closes the connections it gave out as it is disposed, such as a test "
       + "database pool. An exactly-once endpoint whose own container holds the test databases of Compze.Sql.*.Testing disposes them with its container, "
       + "and releases its process lock after that, last. Register the test databases on a root container that outlives the endpoint, and build the "
       + "endpoint in a clone of that root.");
   }
}

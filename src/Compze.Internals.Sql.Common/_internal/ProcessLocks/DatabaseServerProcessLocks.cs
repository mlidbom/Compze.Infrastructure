using System.Globalization;
using Compze.Internals.TransactionsBX;
using Compze.Threading.Tasks;
using Compze.Internals.Sql.Common._private.ProcessLocks;
using Compze.Internals.Sql.Common.Commands;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Threading;
using Holders = Compze.Internals.Sql.Common._internal.ProcessLocks.DatabaseProcessLockHolderSchemaStrings;

namespace Compze.Internals.Sql.Common._internal.ProcessLocks;

///<summary>Implements <see cref="IDatabaseProcessLocks"/> with session-scoped locks. Each database engine supplies<br/>
/// the commands to take, check and release a lock and to record its holder.</summary>
///<remarks>Only sessions known to hold no lock may return to the dedicated pool. A session can return after a successful<br/>
/// release, after all attempts were rejected or after reading the holder or handover requester. Otherwise<br/>
/// <see cref="ConnectionSource{TConnection,TSettings}.DiscardSession"/> ends it. Returning a locked session would block<br/>
/// other processes and let the next borrower reenter the lock on that session.</remarks>
///<remarks>Attempts repeat on the same session every <see cref="PollInterval"/> in real time. The first attempt after<br/>
/// release wins. The container's <see cref="TimeProvider"/> controls the timeout independently of polling, so advancing<br/>
/// a test clock can end a wait and a release is detected even if that clock stands still.</remarks>
abstract class DatabaseServerProcessLocks<TConnection, TSettings> : IDatabaseProcessLocks
   where TConnection : DbConnection
   where TSettings : DbConnectionStringBuilder, new()
{
   // ReSharper disable once StaticMemberInGenericType The same interval for every driver.
   static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

   ///<summary>The name the database server shows for the sessions that hold the locks: each engine's subclass sets it on them.</summary>
   protected const string LockSessionApplicationName = "Compze process locks";

   ///<summary>Dedicated pool for locks and for reading the recorded holder or handover requester. A unit of work<br/>
   /// can hold the last connection in its own pool when its lock attempt is rejected and it needs the holder's details.</summary>
   readonly ConnectionSource<TConnection, TSettings> _lockSessionSource;

   readonly TimeProvider _clock;

   ///<summary>Uses the dedicated pool <paramref name="lockSessionSource"/> for sessions outside ambient transactions<br/>
   /// and <paramref name="clock"/> for timeouts and keepalives.</summary>
   protected DatabaseServerProcessLocks(ConnectionSource<TConnection, TSettings> lockSessionSource, TimeProvider clock)
   {
      _lockSessionSource = lockSessionSource;
      _clock = clock;
   }

   ///<summary>Whether the driver reports a command that a cancellation interrupted as this failure, such as a database error, rather than<br/>
   /// as an <see cref="OperationCanceledException"/>: a keepalive interrupted by the release, or a take interrupted by its caller's token.</summary>
   protected virtual bool IsCommandCancellation(Exception failure) => false;

   ///<summary>Creates the holder table, <see cref="Holders.TableName"/>, unless it exists: the engine's schema manager does, once.</summary>
   protected abstract void EnsureHolderTableExists();

   ///<summary>Sets up <paramref name="command"/>, on the session that is to hold the lock, to try to take the lock named<br/>
   /// <paramref name="lockName"/> without waiting: its scalar is 1 when it took the lock, and 0 when another session holds it.</summary>
   protected abstract void ConfigureTakeCommand(DbCommand command, string lockName);

   ///<summary>Sets up <paramref name="command"/>, on the session that holds it, to release the lock named <paramref name="lockName"/>.</summary>
   protected abstract void ConfigureReleaseCommand(DbCommand command, string lockName);

   ///<summary>Configures <paramref name="command"/> to check <paramref name="lockName"/> without taking it.<br/>
   /// Returns 1 if a session holds the lock and 0 otherwise.</summary>
   protected abstract void ConfigureLockStatusCommand(DbCommand command, string lockName);

   ///<summary>The command that records <c>@Holder</c> as the holder of the lock named <c>@LockName</c> in the holder table, adding its row or<br/>
   /// changing it.</summary>
   protected abstract string RecordHolderSql { get; }

   const string ReadRecordedHolderSql = $"SELECT {Holders.Holder} FROM {Holders.TableName} WHERE {Holders.LockName} = @{Holders.LockName}";

   public IDatabaseProcessLockHold? TryTake(string lockName, string purpose, WaitTimeout waitTimeout, Action<Exception> onLockLost, Action<DbConnection>? onTaken)
   {
      DatabaseProcessLockHolder.ValidateLockName(lockName);
      var holder = DatabaseProcessLockHolder.DescribeCurrentHolder(purpose);
      EnsureHolderTableExists();
      var session = _lockSessionSource.Open();
      var sessionTransferred = false;
      var mayHoldLock = false;
      try
      {
         var waitBegan = _clock.GetTimestamp();
         while(!TryTakeOnce())
         {
            if(GetRemainingWait(waitBegan, waitTimeout) is not {} timeLeft) return null;
            Thread.Sleep(timeLeft < PollInterval ? timeLeft : PollInterval);
         }

         //Record the holder on the same session before transferring ownership to the caller.
         using(var record = CreateRecordHolderCommand(session, lockName, holder)) record.ExecuteNonQuery();
         onTaken?.Invoke(session);
         sessionTransferred = true;
         return CreateLockHold(session, lockName, onLockLost);
      }
      finally
      {
         if(!sessionTransferred)
         {
            if(mayHoldLock) _lockSessionSource.DiscardSession(session);
            else session.Dispose();
         }
      }

      bool TryTakeOnce()
      {
         mayHoldLock = true; //Until the server answers that another session holds it.
         using var attempt = session.CreateCommand();
         ConfigureTakeCommand(attempt, lockName);
         var taken = WasTaken(attempt.ExecuteScalar(), lockName);
         mayHoldLock = taken;
         return taken;
      }
   }

   public async Task<IDatabaseProcessLockHold?> TryTakeAsync(string lockName, string purpose, WaitTimeout waitTimeout, Action<Exception> onLockLost) =>
      await TryTakeOnNewSessionAsync(lockName, purpose, waitTimeout, CancellationToken.None).caf() is {} session
         ? CreateLockHold(session, lockName, onLockLost)
         : null;

   public async Task<HandoverTakeOutcome> TryTakeWithHandoverAsync(string lockName, string purpose, WaitTimeout waitTimeout, Action<Exception> onLockLost, CancellationToken cancellationToken)
   {
      var waitBegan = _clock.GetTimestamp();
      if(await TryTakeOnNewSessionAsync(lockName, purpose, WaitTimeout.Zero, cancellationToken).caf() is {} free)
         return new HandoverTakeOutcome { Hold = CreateLockHold(free, lockName, onLockLost) };

      var requestLockName = GetHandoverRequestLockName(lockName);
      if(await TryTakeOnNewSessionAsync(requestLockName, $"{purpose}, once its holder lets go of it", GetRemainingTimeout(waitTimeout, waitBegan), cancellationToken).caf() is not {} requestSession)
         return HandoverTakeOutcome.RejectedWhileAnotherRequestPending;

      var requestStartedAt = _clock.GetTimestamp();
      return await TryTakeOnNewSessionDuringHandoverAsync(requestSession, requestLockName, lockName, purpose, GetRemainingTimeout(waitTimeout, waitBegan), cancellationToken).caf() is {} taken
                ? new HandoverTakeOutcome { Hold = CreateLockHold(taken, lockName, onLockLost) }
                : HandoverTakeOutcome.RejectedAfterRequest(_clock.GetElapsedTime(requestStartedAt));
   }

   ///<summary>Tries to take <paramref name="lockName"/> on a new session while <paramref name="requestSession"/> holds<br/>
   /// <paramref name="requestLockName"/>. Disposes the request lock before returning the new session or null on timeout.</summary>
   ///<remarks>The request has its own keepalive. If the wait, keepalive or release fails, discard any newly acquired<br/>
   /// session and report all failures. The new holder must never see its own handover request.</remarks>
   async Task<TConnection?> TryTakeOnNewSessionDuringHandoverAsync(TConnection requestSession, string requestLockName, string lockName, string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken)
   {
      Exception? requestSessionFailure = null;
      TConnection? taken = null;
      var failures = new FailureGatherer();
      //Collect wait and release failures separately. Disposing the hold explicitly releases the request lock.
      await failures.RunAsync(async () =>
      {
         var requestLock = CreateLockHold(requestSession, requestLockName, sessionDeath => requestSessionFailure = sessionDeath);
         await using(requestLock.caf()) await failures.RunAsync(async () => taken = await TryTakeOnNewSessionAsync(lockName, purpose, waitTimeout, cancellationToken).caf()).caf();
      }).caf();
      if(requestSessionFailure is {} failure) failures.Add(RequestLockMayStillBeHeld(failure));
      if(failures.Count != 0 && taken is {} sessionToDiscard) await failures.RunAsync(() => _lockSessionSource.DiscardSessionAsync(sessionToDiscard).AsTask()).caf();
      failures.ThrowIfAny($"Multiple failures during handover of database process lock \"{lockName}\" while waiting for the lock, "
                        + "releasing the request lock or discarding the session that acquired the lock.");
      return taken;

      InvalidOperationException RequestLockMayStillBeHeld(Exception sessionDeath) =>
         new($"The session requesting a handover of database process lock \"{lockName}\" ended while waiting. "
           + "The server may still hold the request lock. Returning a hold could cause this process to release the lock "
           + "in response to its own request.", sessionDeath);
   }

   public async Task<string?> FindHandoverRequesterAsync(string lockName, CancellationToken cancellationToken)
   {
      var requestLockName = GetHandoverRequestLockName(lockName);
      DatabaseProcessLockHolder.ValidateLockName(requestLockName);
      EnsureHolderTableExists();
      return await TransactionScopeBX.SuppressAmbientAsync(async () =>
      {
         var session = await _lockSessionSource.OpenAsync(cancellationToken).caf();
         await using(session.caf())
         {
            if(!await IsHeldAsync(session, requestLockName, cancellationToken).caf()) return null;
            return await FindRecordedHolderAsync(session, requestLockName, cancellationToken).caf()
                ?? "by a process with no recorded handover request. The requester may still be recording it, "
                 + "or the database may have been emptied while the request was pending";
         }
      }).caf();
   }

   ///<summary>The request lock for <paramref name="lockName"/>. Its prefix and the requester's purpose suffix in<br/>
   /// <see cref="TryTakeWithHandoverAsync"/> are stored verbatim and must match across versions.</summary>
   static string GetHandoverRequestLockName(string lockName) => $"Asking for {lockName}";

   ///<summary>Checks whether any session holds <paramref name="lockName"/> without taking the lock.</summary>
   async Task<bool> IsHeldAsync(TConnection session, string lockName, CancellationToken cancellationToken)
   {
      var test = session.CreateCommand();
      await using(test.caf())
      {
         ConfigureLockStatusCommand(test, lockName);
         var answer = await test.ExecuteScalarAsync(cancellationToken).caf();
         return answer is null or DBNull
                   ? throw FailedToAnswer()
                   : Convert.ToInt64(answer, CultureInfo.InvariantCulture) switch
                   {
                      1 => true,
                      0 => false,
                      _ => throw FailedToAnswer()
                   };

         InvalidOperationException FailedToAnswer() => new($"Testing whether a session holds the database process lock \"{lockName}\" failed instead of answering: it returned {answer ?? "null"}.");
      }
   }

   ///<remarks>Always discard the session because <paramref name="work"/> may leave settings, temporary tables or locks<br/>
   /// on it. If the work fails, ending the session releases the lock without risking another command on that session.</remarks>
   public async Task<bool> TryRunWithLockHeldAsync(string lockName, string purpose, WaitTimeout waitTimeout, Func<DbConnection, Task> work, CancellationToken cancellationToken)
   {
      if(await TryTakeOnNewSessionAsync(lockName, purpose, waitTimeout, cancellationToken).caf() is not {} session) return false;
      try
      {
         await work(session).caf();
         await ReleaseAsync(session, lockName).caf();
         return true;
      }
      finally
      {
         await _lockSessionSource.DiscardSessionAsync(session).caf();
      }
   }

   ///<summary>Returns a session holding <paramref name="lockName"/> with this process recorded as its holder for<br/>
   /// <paramref name="purpose"/>, or null if the lock is still held after <paramref name="waitTimeout"/>.</summary>
   async Task<TConnection?> TryTakeOnNewSessionAsync(string lockName, string purpose, WaitTimeout waitTimeout, CancellationToken cancellationToken)
   {
      DatabaseProcessLockHolder.ValidateLockName(lockName);
      var holder = DatabaseProcessLockHolder.DescribeCurrentHolder(purpose);
      EnsureHolderTableExists();
      var session = await _lockSessionSource.OpenAsync(cancellationToken).caf();
      var sessionTransferred = false;
      var mayHoldLock = false;
      try
      {
         var waitBegan = _clock.GetTimestamp();
         while(!await TryTakeOnceAsync().caf())
         {
            if(GetRemainingWait(waitBegan, waitTimeout) is not {} timeLeft) return null;
            await Task.Delay(timeLeft < PollInterval ? timeLeft : PollInterval, cancellationToken).caf();
         }

         //Record the holder on the same session before transferring ownership to the caller.
         var record = CreateRecordHolderCommand(session, lockName, holder);
         await using(record.caf()) await record.ExecuteNonQueryAsync(cancellationToken).caf();
         sessionTransferred = true;
         return session;
      }
      catch(Exception failure) when(cancellationToken.IsCancellationRequested && IsCommandCancellation(failure))
      {
         //SqlClient reports a command that cancellationToken interrupted as a database error, or as an invalid operation before it sends
         //the command, not as a cancellation.
         throw new OperationCanceledException(failure.Message, failure, cancellationToken);
      }
      finally
      {
         if(!sessionTransferred)
         {
            if(mayHoldLock) await _lockSessionSource.DiscardSessionAsync(session).caf();
            else await session.DisposeAsync().caf();
         }
      }

      async Task<bool> TryTakeOnceAsync()
      {
         mayHoldLock = true; //Until the server answers that another session holds it.
         var attempt = session.CreateCommand();
         await using(attempt.caf())
         {
            ConfigureTakeCommand(attempt, lockName);
            var taken = WasTaken(await attempt.ExecuteScalarAsync(cancellationToken).caf(), lockName);
            mayHoldLock = taken;
            return taken;
         }
      }
   }

   ///<summary>Releases the lock named <paramref name="lockName"/>, which <paramref name="session"/> holds.</summary>
   async Task ReleaseAsync(TConnection session, string lockName)
   {
      var release = session.CreateCommand();
      await using(release.caf())
      {
         ConfigureReleaseCommand(release, lockName);
         await release.ExecuteNonQueryAsync().caf();
      }
   }

   ///<summary>The hold of the lock named <paramref name="lockName"/>, which <paramref name="session"/> has taken.</summary>
   DatabaseProcessLockSession CreateLockHold(TConnection session, string lockName, Action<Exception> onLockLost) =>
      new(session, lockName, release => ConfigureReleaseCommand(release, lockName), () => _lockSessionSource.DiscardSession(session), IsCommandCancellation, onLockLost, _clock);

   public string? FindRecordedHolder(string lockName)
   {
      EnsureHolderTableExists();
      return TransactionScopeBX.SuppressAmbient(() =>
      {
         using var session = _lockSessionSource.Open();
         using var read = session.CreateCommand();
         read.CommandText = ReadRecordedHolderSql;
         AddParameter(read, Holders.LockName, lockName);
         return read.ExecuteScalar() as string;
      });
   }

   public async Task<string?> FindRecordedHolderAsync(string lockName)
   {
      EnsureHolderTableExists();
      return await TransactionScopeBX.SuppressAmbientAsync(async () =>
      {
         var session = await _lockSessionSource.OpenAsync(CancellationToken.None).caf();
         await using(session.caf()) return await FindRecordedHolderAsync(session, lockName, CancellationToken.None).caf();
      }).caf();
   }

   public string GetDatabaseDescription() =>
      TransactionScopeBX.SuppressAmbient(() =>
      {
         using var session = _lockSessionSource.Open();
         return FormatDatabaseDescription(session);
      });

   public async Task<string> GetDatabaseDescriptionAsync() =>
      await TransactionScopeBX.SuppressAmbientAsync(async () =>
      {
         var session = await _lockSessionSource.OpenAsync(CancellationToken.None).caf();
         await using(session.caf()) return FormatDatabaseDescription(session);
      }).caf();

   ///<summary>The database <paramref name="session"/> is connected to, and its server, as the session names them: see <see cref="GetDatabaseDescription"/>.</summary>
   static string FormatDatabaseDescription(TConnection session) => $"{session.Database} on server {session.DataSource}";

   ///<summary>The holder of the lock named <paramref name="lockName"/>, as the holder table records it, read on <paramref name="session"/>.<br/>
   /// <paramref name="cancellationToken"/> cuts the read short.</summary>
   static async Task<string?> FindRecordedHolderAsync(TConnection session, string lockName, CancellationToken cancellationToken)
   {
      var read = session.CreateCommand();
      await using(read.caf())
      {
         read.CommandText = ReadRecordedHolderSql;
         AddParameter(read, Holders.LockName, lockName);
         return await read.ExecuteScalarAsync(cancellationToken).caf() as string;
      }
   }

   DbCommand CreateRecordHolderCommand(DbConnection session, string lockName, string holder)
   {
      var command = session.CreateCommand();
      AddParameter(command, Holders.LockName, lockName);
      AddParameter(command, Holders.Holder, holder);
      return command.SetCommandText(RecordHolderSql);
   }

   ///<summary>Adds the parameter <paramref name="name"/> to <paramref name="command"/>, with the value <paramref name="value"/>.</summary>
   protected static void AddParameter(DbCommand command, string name, object value)
   {
      var parameter = command.CreateParameter();
      parameter.ParameterName = name;
      parameter.Value = value;
      command.Parameters.Add(parameter);
   }

   ///<summary>The server returns 1 for success or 0 for rejection. Any other result indicates a failed command.</summary>
   static bool WasTaken(object? answer, string lockName)
   {
      return answer is null or DBNull
                ? throw FailedToAnswer()
                : Convert.ToInt64(answer, CultureInfo.InvariantCulture) switch
                {
                   1 => true,
                   0 => false,
                   _ => throw FailedToAnswer()
                };

      InvalidOperationException FailedToAnswer() => new($"Trying to take the database process lock \"{lockName}\" failed instead of answering: it returned {answer ?? "null"}.");
   }

   ///<summary>How much longer a take whose wait began at <paramref name="waitBegan"/>, a timestamp of the locks' clock, may wait, at most a<br/>
   /// <see cref="PollInterval"/> for an infinite <paramref name="waitTimeout"/>: null when it has waited all it may.</summary>
   TimeSpan? GetRemainingWait(long waitBegan, WaitTimeout waitTimeout)
   {
      if(waitTimeout.IsInfinite) return PollInterval;
      var timeLeft = waitTimeout.Value - _clock.GetElapsedTime(waitBegan);
      return timeLeft > TimeSpan.Zero ? timeLeft : null;
   }

   ///<summary>What is left of <paramref name="waitTimeout"/> since <paramref name="waitBegan"/>, a timestamp of the locks' clock: none once it<br/>
   /// has all passed.</summary>
   WaitTimeout GetRemainingTimeout(WaitTimeout waitTimeout, long waitBegan)
   {
      if(waitTimeout.IsInfinite) return waitTimeout;
      var rest = waitTimeout.Value - _clock.GetElapsedTime(waitBegan);
      return rest > TimeSpan.Zero ? new WaitTimeout(rest) : WaitTimeout.Zero;
   }
}

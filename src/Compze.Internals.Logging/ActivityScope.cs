using System.Diagnostics;
using System.Runtime.CompilerServices;
using Compze.Internals.Logging._private;

// ReSharper disable UnusedMember.Global Diagnostics API — used occasionally while researching performance, and by sibling apps built on our logging.
// ReSharper disable UnusedType.Global

namespace Compze.Internals.Logging;

///<summary>
/// Traces a named, ongoing process — an activity — as a whole. Started via <see cref="ILoggerMI.StartActivity"/>,
/// which begins a <see cref="System.Diagnostics.Activity"/> and logs an "activity started" line. While it runs the
/// activity is the ambient <see cref="Activity.Current"/>, so every log line emitted by any Compze logger — across
/// awaits and threads — is automatically tagged with the activity's name and a unique id, without threading this handle
/// anywhere. Read elapsed time with <see cref="LogElapsed"/>, mark failure with <see cref="Fail(string)"/> or
/// <see cref="Fail(Exception)"/>, and dispose it (the end of a <c>using</c> block) to stop the activity and log how long it
/// took — or that it failed, and why. Add <c>{Activity}</c> to your output template to see the name on each line.
///</summary>
public interface IActivityScope : IDisposable
{
   ///<summary>The time elapsed since the activity was started.</summary>
   TimeSpan Elapsed { get; }

   ///<summary>Logs "<paramref name="milestone"/> (+N.Nms)" — the milestone reached and how far into the activity it was reached. Repeatable.</summary>
   Unit LogElapsed(string milestone, [CallerMemberName] string caller = "");

   ///<summary>
   /// Marks the activity as failed because of <paramref name="exception"/>: disposing the <see cref="IActivityScope"/> then logs<br/>
   /// "activity failed after N.Nms: " with the exception's type and <see cref="Exception.Message"/>, rather than that the activity<br/>
   /// completed, and sets the status of the underlying <see cref="Activity"/> to <see cref="ActivityStatusCode.Error"/>, with the<br/>
   /// <see cref="Exception.Message"/> as its description.
   ///</summary>
   ///<remarks>
   /// The stack trace is not logged: log the <paramref name="exception"/> itself where you catch it if you need it.<br/>
   /// When the activity is marked as failed more than once, by this method or <see cref="Fail(string)"/>, the last call decides.
   ///</remarks>
   void Fail(Exception exception);

   ///<summary>
   /// Marks the activity as failed because of <paramref name="reason"/>, for a failure without an exception: disposing the<br/>
   /// <see cref="IActivityScope"/> then logs "activity failed after N.Nms: <paramref name="reason"/>", rather than that the activity<br/>
   /// completed, and sets the status of the underlying <see cref="Activity"/> to <see cref="ActivityStatusCode.Error"/>, with the<br/>
   /// <paramref name="reason"/> as its description.
   ///</summary>
   ///<remarks>When the activity is marked as failed more than once, by this method or <see cref="Fail(Exception)"/>, the last call decides.</remarks>
   void Fail(string reason);

   ///<summary>Re-establishes this activity as the ambient <see cref="Activity.Current"/> for the duration of the returned scope, so lines logged on a path that did not inherit it — a later dispatcher turn, a timer tick, a fresh callback — are tagged with it. Dispose the returned scope to restore the previously current activity.</summary>
   IDisposable MakeCurrent();

   internal static IActivityScope Start(ILogger parentLogger, string activityName, LogLevel level) => ActivityScope.Start(parentLogger, activityName, level);

   private sealed class ActivityScope : IActivityScope
   {
      readonly ILevelLogger _log;
      readonly Activity _activity;
      readonly long _startedTimestamp;
      ActivityFailure? _failure;
      int _stopped;

      ActivityScope(ILevelLogger log, Activity activity, long startedTimestamp)
      {
         _log = log;
         _activity = activity;
         _startedTimestamp = startedTimestamp;
      }

      // ReSharper disable once MemberHidesStaticFromOuterClass
      internal static IActivityScope Start(ILogger logger, string activityName, LogLevel level)
      {
         var levelLogger = LevelView(logger, level);
#pragma warning disable CA2000 // The Activity is owned by the returned IActivityScope, which disposes it (restoring the previous Activity.Current) when the scope is disposed.
         var activity = new Activity(activityName).Start();
#pragma warning restore CA2000
         var scope = new ActivityScope(levelLogger, activity, Stopwatch.GetTimestamp());
         scope._log.Log("activity started");
         return scope;
      }

      static ILevelLogger LevelView(ILogger logger, LogLevel level) => level switch
      {
         LogLevel.Trace    => logger.Trace(),
         LogLevel.Debug    => logger.Debug(),
         LogLevel.Info     => logger.Info(),
         LogLevel.Warning  => logger.Warning(),
         LogLevel.Error    => logger.Error(),
         LogLevel.Critical => logger.Critical(),
         _                 => throw new ArgumentOutOfRangeException(nameof(level), level, "Not a LogLevel member.")
      };

      public TimeSpan Elapsed => Stopwatch.GetElapsedTime(_startedTimestamp);

      public Unit LogElapsed(string milestone, [CallerMemberName] string caller = "")
      {
         if(!_log.IsEnabled()) return unit;
         var elapsedMs = Stopwatch.GetElapsedTime(_startedTimestamp).TotalMilliseconds;
         return _log.Log($"{milestone} (+{elapsedMs:F1}ms)", caller);
      }

      public void Fail(Exception exception) => _failure = new ActivityFailure.WithException(exception);
      public void Fail(string reason) => _failure = new ActivityFailure.WithReason(reason);

      public IDisposable MakeCurrent()
      {
         var previous = Activity.Current;
         Activity.Current = _activity;
         return new Disposable(() => Activity.Current = previous);
      }

      public void Dispose()
      {
         if(Interlocked.CompareExchange(ref _stopped, 1, 0) != 0) return;
         var elapsedMs = Stopwatch.GetElapsedTime(_startedTimestamp).TotalMilliseconds;
         if(_failure is {} failure)
         {
            _activity.SetStatus(ActivityStatusCode.Error, failure.StatusDescription);
            if(_log.IsEnabled()) failure.LogTo(_log, elapsedMs, caller: nameof(Dispose));
         }
         else
         {
            _activity.SetStatus(ActivityStatusCode.Ok);
            if(_log.IsEnabled()) _log.Log($"activity completed in {elapsedMs:F1}ms");
         }
         _activity.Dispose();
      }
   }
}

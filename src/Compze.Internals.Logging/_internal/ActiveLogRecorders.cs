using System.Collections.Immutable;

namespace Compze.Internals.Logging._internal;

///<summary>
/// The <see cref="ILogLineRecorder"/>s that get the lines the process logs, beside the <see cref="CompzeLogger.Backend"/>.<br/>
/// Each instance is an immutable set of them, so that a logger reads the <see cref="_current"/> one without a lock.
///</summary>
sealed class ActiveLogRecorders
{
   ///<summary>Null while no recorder is active, as in production, where this is all that a logger reads here.</summary>
   static ActiveLogRecorders? _current;

   readonly ILogLineRecorder[] _recorders;
   readonly LogLevel _lowestLevel;

   ActiveLogRecorders(ILogLineRecorder[] recorders)
   {
      _recorders = recorders;
      _lowestLevel = recorders.Min(it => it.Level);
   }

   ///<summary>Whether any active recorder gets the lines at <paramref name="level"/>.</summary>
   internal static bool IsRecording(LogLevel level) => Volatile.Read(ref _current) is {} current && level >= current._lowestLevel;

   ///<summary>Passes <paramref name="line"/> to each active recorder that gets the lines at its level.</summary>
   internal static void Record(LogLine line) => Volatile.Read(ref _current)?.PassToRecorders(line);

   internal static void Add(ILogLineRecorder recorder) => ImmutableInterlocked.Update(ref _current, it => SetOf([..RecordersIn(it), recorder]));
   internal static void Remove(ILogLineRecorder recorder) => ImmutableInterlocked.Update(ref _current, it => SetOf([..RecordersIn(it).Where(other => other != recorder)]));

   static ActiveLogRecorders? SetOf(ILogLineRecorder[] recorders) => recorders.Length > 0 ? new ActiveLogRecorders(recorders) : null;
   static ILogLineRecorder[] RecordersIn(ActiveLogRecorders? set) => set?._recorders ?? [];

   void PassToRecorders(LogLine line)
   {
      foreach(var recorder in _recorders)
      {
         if(line.Level >= recorder.Level) recorder.Record(line);
      }
   }
}

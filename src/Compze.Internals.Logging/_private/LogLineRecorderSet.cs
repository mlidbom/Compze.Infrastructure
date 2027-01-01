using Compze.Internals.Logging._internal;

namespace Compze.Internals.Logging._private;

///<summary>One or more <see cref="ILogLineRecorder"/>s. It is immutable, so that a logger uses the current one of the <see cref="ActiveLogRecorders"/> without a lock.</summary>
sealed class LogLineRecorderSet
{
   readonly ILogLineRecorder[] _recorders;
   readonly LogLevel _lowestLevel;

   internal LogLineRecorderSet(ILogLineRecorder[] recorders)
   {
      _recorders = recorders;
      _lowestLevel = recorders.Min(it => it.Level);
   }

   ///<summary>Whether any of the recorders gets the lines at <paramref name="level"/>.</summary>
   internal bool IsRecording(LogLevel level) => level >= _lowestLevel;

   ///<summary>Passes <paramref name="line"/> to each of the recorders that gets the lines at its level.</summary>
   internal void Record(LogLine line)
   {
      foreach(var recorder in _recorders)
      {
         if(line.Level >= recorder.Level) recorder.Record(line);
      }
   }

   internal LogLineRecorderSet With(ILogLineRecorder recorder) => new([.._recorders, recorder]);

   ///<summary>The set without <paramref name="recorder"/>, or null when that leaves no recorder.</summary>
   internal LogLineRecorderSet? Without(ILogLineRecorder recorder)
   {
      var others = _recorders.Where(it => it != recorder).ToArray();
      return others.Length > 0 ? new LogLineRecorderSet(others) : null;
   }
}

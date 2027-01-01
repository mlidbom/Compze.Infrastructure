using System.Collections.Concurrent;
using Compze.Internals.Logging._internal;

namespace Compze.Internals.Logging.Testing._private;

sealed class LogRecorder : ILogRecorder, ILogLineRecorder
{
   readonly ConcurrentQueue<RecordedLogLine> _lines = new();

   LogRecorder(LogLevel level) => Level = level;

   internal static LogRecorder Start(LogLevel level)
   {
      var recorder = new LogRecorder(level);
      ActiveLogRecorders.Add(recorder);
      return recorder;
   }

   public LogLevel Level { get; }

   public IReadOnlyList<IRecordedLogLine> Lines => [.._lines];

   public void Record(LogLine line) => _lines.Enqueue(new RecordedLogLine(line));

   public void Dispose() => ActiveLogRecorders.Remove(this);
}

using System.Diagnostics;

namespace Compze.Internals.Logging.Testing._private;

///<summary>Made on the thread that logs the line, while it logs it: only then is <see cref="Activity.Current"/> the activity the line is logged within.</summary>
sealed class RecordedLogLine : IRecordedLogLine
{
   internal RecordedLogLine(LogLine line)
   {
      Level = line.Level;
      RenderedMessage = line.RenderedMessage();
      Exception = line.Exception;
      ActivityName = Activity.Current?.OperationName;
   }

   public LogLevel Level { get; }
   public string RenderedMessage { get; }
   public Exception? Exception { get; }
   public string? ActivityName { get; }
}

using System.Diagnostics;

namespace Compze.Internals.Logging.Testing;

///<summary>A line that an <see cref="ILogRecorder"/> recorded.</summary>
public interface IRecordedLogLine
{
   ///<summary>How severe the line is.</summary>
   LogLevel Level { get; }

   ///<summary>
   /// The message as text, with the values that were logged filled in, as <see cref="LogLine.RenderedMessage"/> returned it when<br/>
   /// the line was logged: a value that changes later doesn't change it.
   ///</summary>
   string RenderedMessage { get; }

   ///<summary>The exception the line reports, or null when it reports none.</summary>
   Exception? Exception { get; }

   ///<summary>
   /// The name of the activity that the line was logged within, such as one that <see cref="ILoggerMI.StartActivity"/> started, or<br/>
   /// null when there was none: the <see cref="Activity.OperationName"/> of <see cref="Activity.Current"/>.
   ///</summary>
   string? ActivityName { get; }
}

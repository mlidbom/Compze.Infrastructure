using Compze.Internals.Logging.Testing._private;

namespace Compze.Internals.Logging.Testing;

///<summary>
/// Records the lines that the process logs through <see cref="CompzeLogger"/>'s loggers, from <see cref="Start"/> until it is<br/>
/// disposed, for a specification of what code logs:
/// <code>
/// using var log = ILogRecorder.Start(LogLevel.Warning);
/// await client.ConnectAsync(unreachableAddress);
/// log.Lines.Must(it => it.Any(line => line.RenderedMessage.Contains(unreachableAddress)));
/// </code>
///</summary>
///<remarks>
/// <b>It records what the entire process logs,</b> on every thread, not only what the specification that started it causes.<br/>
/// A specification that runs beside others finds its own lines by something unique in them, such as the address above. One that<br/>
/// can't, such as one that specifies that nothing at all is logged, must run alone.<br/>
/// <br/>
/// <b>The log itself stays as it is:</b> <see cref="CompzeLogger.Backend"/> gets exactly the lines that it gets without a recorder.<br/>
/// Any number of recorders can be active at once, each with a level of its own, and disposing one doesn't affect the others.<br/>
/// <br/>
/// What is logged within <see cref="CompzeLogger.SuppressLoggingWhileRunningAsync"/> isn't recorded.
///</remarks>
public interface ILogRecorder : IDisposable
{
   ///<summary>
   /// Starts to record every line at <paramref name="level"/> or above, whatever <see cref="CompzeLogger.LogLevel"/> is, and<br/>
   /// whatever level <see cref="ILogger.WithLogLevel"/> gave the logger.
   ///</summary>
   ///<remarks>
   /// Until the recorder is disposed, <see cref="ILogger.IsEnabled"/> returns true for these levels in the entire process, so all<br/>
   /// code that logs at them does the work of building its lines.
   ///</remarks>
   static ILogRecorder Start(LogLevel level) => LogRecorder.Start(level);

   ///<summary>
   /// The lines recorded so far, in the order they were logged. Each read returns a new list, to which no later line is added.<br/>
   /// It can be read while lines are being logged, and after the recorder is disposed.
   ///</summary>
   IReadOnlyList<IRecordedLogLine> Lines { get; }
}

using Compze.Internals.Logging.Testing;

namespace Compze.Internals.Logging.Specifications.Recording;

///<summary>
/// Four threads each log a thousand numbered lines while one <see cref="ILogRecorder"/> records them all, the specification's own<br/>
/// thread reads its lines again and again, and it starts and disposes other recorders meanwhile.
///</summary>
public class When_several_threads_log_while_log_recorders_start_and_stop
{
   const int ThreadCount = 4;
   const int LinesPerThread = 1000;

   readonly IReadOnlyList<string> _recorded;
   readonly List<IReadOnlyList<IRecordedLogLine>> _readMeanwhile = [];

   public When_several_threads_log_while_log_recorders_start_and_stop()
   {
      CapturingLogBackend.Install();
      var logger = CompzeLogger.For<When_several_threads_log_while_log_recorders_start_and_stop>();
      using var recorder = ILogRecorder.Start(LogLevel.Debug);

      var threads = Enumerable.Range(0, ThreadCount).Select(thread => new Thread(() => LogLinesOf(thread))).ToList();
      threads.ForEach(it => it.Start());
      while(threads.Any(it => it.IsAlive))
      {
         using var anotherRecorder = ILogRecorder.Start(LogLevel.Trace);
         _readMeanwhile.Add(recorder.Lines);
      }

      _recorded = [..recorder.Lines.Select(it => it.RenderedMessage)];

      void LogLinesOf(int thread)
      {
         for(var line = 0; line < LinesPerThread; line++) logger.Debug(Message(thread, line));
      }
   }

   static string Message(int thread, int line) => $"thread {thread} line {line}";

   [XF] public void every_line_is_recorded_once() => _recorded.Must().HaveCount(ThreadCount * LinesPerThread);

   [XF] public void the_lines_of_each_thread_are_recorded_in_the_order_it_logged_them() =>
      Enumerable.Range(0, ThreadCount)
                .Must(it => it.All(thread => _recorded.Where(message => message.StartsWith($"thread {thread} ", StringComparison.Ordinal))
                                                      .SequenceEqual(Enumerable.Range(0, LinesPerThread).Select(line => Message(thread, line)))));

   [XF] public void each_read_meanwhile_returns_the_lines_recorded_up_to_then() =>
      _readMeanwhile.Must(it => it.All(lines => lines.Select(line => line.RenderedMessage).SequenceEqual(_recorded.Take(lines.Count))));
}

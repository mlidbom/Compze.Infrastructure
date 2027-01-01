using Compze.Internals.Logging.Testing;

namespace Compze.Internals.Logging.Specifications.Recording;

public class When_a_log_recorders_level_is_above_the_log_level_of_the_process : IDisposable
{
   readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
   readonly ILogRecorder _recorder = ILogRecorder.Start(LogLevel.Warning);

   public When_a_log_recorders_level_is_above_the_log_level_of_the_process()
   {
      var logger = CompzeLogger.For<When_a_log_recorders_level_is_above_the_log_level_of_the_process>();
      logger.Info("info");
      logger.Warning("warning");
   }

   public void Dispose()
   {
      _recorder.Dispose();
      GC.SuppressFinalize(this);
   }

   [XF] public void only_the_lines_at_the_recorders_level_and_above_are_recorded() => _recorder.Lines.Select(it => it.RenderedMessage).Must().SequenceEqual(["warning"]);
   [XF] public void the_backend_gets_every_line_at_the_log_level_of_the_process_and_above() => _backend.Captured.Select(it => it.RenderedMessage).Must().SequenceEqual(["info", "warning"]);
}

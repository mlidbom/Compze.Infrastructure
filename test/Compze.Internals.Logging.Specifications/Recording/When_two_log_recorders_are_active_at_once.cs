using Compze.Internals.Logging.Testing;

namespace Compze.Internals.Logging.Specifications.Recording;

///<summary>The first <see cref="ILogRecorder"/> is at <see cref="LogLevel.Debug"/>, the second at <see cref="LogLevel.Warning"/>, and the process logs at <see cref="LogLevel.Info"/>.</summary>
public class When_two_log_recorders_are_active_at_once : IDisposable
{
   readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
   readonly ILogger _logger = CompzeLogger.For<When_two_log_recorders_are_active_at_once>();
   readonly ILogRecorder _first = ILogRecorder.Start(LogLevel.Debug);
   readonly ILogRecorder _second = ILogRecorder.Start(LogLevel.Warning);

   public When_two_log_recorders_are_active_at_once() => LogAtDebugInfoAndWarning("while both are active");

   public void Dispose()
   {
      _first.Dispose();
      _second.Dispose();
      GC.SuppressFinalize(this);
   }

   void LogAtDebugInfoAndWarning(string when)
   {
      _logger.Debug($"debug {when}");
      _logger.Info($"info {when}");
      _logger.Warning($"warning {when}");
   }

   static IEnumerable<string> MessagesOf(ILogRecorder recorder) => recorder.Lines.Select(it => it.RenderedMessage);
   IEnumerable<string> MessagesOfTheBackend => _backend.Captured.Select(it => it.RenderedMessage);

   [XF] public void the_first_records_the_lines_at_its_own_level_and_above() =>
      MessagesOf(_first).Must().SequenceEqual(["debug while both are active", "info while both are active", "warning while both are active"]);

   [XF] public void the_second_records_the_lines_at_its_own_level_and_above() => MessagesOf(_second).Must().SequenceEqual(["warning while both are active"]);

   [XF] public void the_backend_gets_each_line_at_the_log_level_of_the_process_and_above_once() =>
      MessagesOfTheBackend.Must().SequenceEqual(["info while both are active", "warning while both are active"]);

   public class and_the_first_is_disposed_first : When_two_log_recorders_are_active_at_once
   {
      public and_the_first_is_disposed_first()
      {
         _first.Dispose();
         LogAtDebugInfoAndWarning("after the first was disposed");
      }

      [XF] public void the_second_still_records() => MessagesOf(_second).Must().SequenceEqual(["warning while both are active", "warning after the first was disposed"]);
      [XF] public void the_first_records_no_more() => _first.Lines.Must().HaveCount(3);
      [XF] public void the_level_that_only_the_first_recorded_is_no_longer_enabled() => _logger.IsEnabled(LogLevel.Debug).Must().BeFalse();

      public class and_then_the_second : and_the_first_is_disposed_first
      {
         public and_then_the_second()
         {
            _second.Dispose();
            LogAtDebugInfoAndWarning("after both were disposed");
         }

         [XF] public void neither_records_any_more() => _first.Lines.Concat(_second.Lines).Must(it => !it.Any(line => line.RenderedMessage.EndsWith("after both were disposed", StringComparison.Ordinal)));

         [XF] public void the_backend_got_each_line_at_the_log_level_of_the_process_and_above_throughout() =>
            MessagesOfTheBackend.Must().SequenceEqual(["info while both are active", "warning while both are active",
                                                       "info after the first was disposed", "warning after the first was disposed",
                                                       "info after both were disposed", "warning after both were disposed"]);

         [XF] public void the_backend_is_still_the_one_that_was_chosen() => CompzeLogger.Backend.Must().ReferenceEqual(_backend);
      }
   }

   public class and_the_second_is_disposed_first : When_two_log_recorders_are_active_at_once
   {
      public and_the_second_is_disposed_first()
      {
         _second.Dispose();
         LogAtDebugInfoAndWarning("after the second was disposed");
      }

      [XF] public void the_first_still_records_the_lines_at_its_own_level_and_above() =>
         MessagesOf(_first).Skip(3).Must().SequenceEqual(["debug after the second was disposed", "info after the second was disposed", "warning after the second was disposed"]);

      [XF] public void the_second_records_no_more() => _second.Lines.Must().HaveCount(1);

      [XF] public void the_backend_got_each_line_at_the_log_level_of_the_process_and_above_throughout() =>
         MessagesOfTheBackend.Must().SequenceEqual(["info while both are active", "warning while both are active",
                                                    "info after the second was disposed", "warning after the second was disposed"]);
   }

   public class and_the_host_chooses_another_backend : When_two_log_recorders_are_active_at_once
   {
      readonly CapturingLogBackend _backendChosenLater;

      public and_the_host_chooses_another_backend()
      {
         _backendChosenLater = CapturingLogBackend.Install();
         _logger.Warning("after another backend was chosen");
      }

      [XF] public void both_recorders_still_record() => new[] { _first, _second }.Must(it => it.All(recorder => recorder.Lines[^1].RenderedMessage == "after another backend was chosen"));
      [XF] public void the_new_backend_gets_the_line() => _backendChosenLater.Captured.Select(it => it.RenderedMessage).Must().SequenceEqual(["after another backend was chosen"]);
   }
}

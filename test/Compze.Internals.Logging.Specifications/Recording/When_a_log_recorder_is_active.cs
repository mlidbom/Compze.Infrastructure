using Compze.Internals.Logging.Testing;

namespace Compze.Internals.Logging.Specifications.Recording;

///<summary>One <see cref="ILogRecorder"/> at <see cref="LogLevel.Debug"/>, in a process that logs at <see cref="LogLevel.Info"/> to a <see cref="CapturingLogBackend"/>.</summary>
public class When_a_log_recorder_is_active : IDisposable
{
   readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
   readonly ILogRecorder _recorder = ILogRecorder.Start(LogLevel.Debug);
   readonly ILogger _logger = CompzeLogger.For<When_a_log_recorder_is_active>();

   public void Dispose()
   {
      _recorder.Dispose();
      GC.SuppressFinalize(this);
   }

   IEnumerable<string> RecordedMessages => _recorder.Lines.Select(it => it.RenderedMessage);
   IEnumerable<string> MessagesOfTheBackend => _backend.Captured.Select(it => it.RenderedMessage);

   [XF] public void the_backend_is_still_the_one_that_was_chosen() => CompzeLogger.Backend.Must().ReferenceEqual(_backend);
   [XF] public void the_log_level_of_the_process_is_still_Info() => CompzeLogger.LogLevel.Must().Be(LogLevel.Info);
   [XF] public void the_recorders_level_is_enabled() => _logger.IsEnabled(LogLevel.Debug).Must().BeTrue();
   [XF] public void the_level_below_the_recorders_is_not_enabled() => _logger.IsEnabled(LogLevel.Trace).Must().BeFalse();

   public class and_a_line_is_logged_at_each_level : When_a_log_recorder_is_active
   {
      public and_a_line_is_logged_at_each_level()
      {
         _logger.Trace("trace");
         _logger.Debug("debug");
         _logger.Info("info");
         _logger.Warning("warning");
         _logger.Error("error");
         _logger.Critical("critical");
      }

      [XF] public void the_lines_at_the_recorders_level_and_above_are_recorded_in_order() =>
         RecordedMessages.Must().SequenceEqual(["debug", "info", "warning", "error", "critical"]);

      [XF] public void each_recorded_line_has_the_level_it_was_logged_at() =>
         _recorder.Lines.Select(it => it.Level).Must().SequenceEqual([LogLevel.Debug, LogLevel.Info, LogLevel.Warning, LogLevel.Error, LogLevel.Critical]);

      [XF] public void the_backend_gets_only_the_lines_at_the_log_level_of_the_process_and_above() =>
         MessagesOfTheBackend.Must().SequenceEqual(["info", "warning", "error", "critical"]);
   }

   public class and_a_line_below_the_log_level_of_the_process_is_logged_in_each_way_there_is : When_a_log_recorder_is_active
   {
      public and_a_line_below_the_log_level_of_the_process_is_logged_in_each_way_there_is()
      {
         var number = 1;
         _logger.Debug("plain {1}");
         _logger.Debug("template {number}", [number]);
         _logger.Debug($"interpolated {number}");
         _logger.Debug().Log("plain, through an ILevelLogger");
         _logger.Debug().Log($"interpolated, through an ILevelLogger {number}");
      }

      [XF] public void each_is_recorded_with_its_values_filled_in() =>
         RecordedMessages.Must().SequenceEqual(["plain {1}", "template 1", "interpolated 1", "plain, through an ILevelLogger", "interpolated, through an ILevelLogger 1"]);

      [XF] public void the_backend_gets_none_of_them() => _backend.Captured.Must().BeEmpty();
   }

   public class and_an_interpolated_string_is_logged_below_the_recorders_level : When_a_log_recorder_is_active
   {
      readonly bool _expressionWasEvaluated;
      public and_an_interpolated_string_is_logged_below_the_recorders_level() => _logger.Trace($"{_expressionWasEvaluated = true}");

      [XF] public void it_is_not_recorded() => _recorder.Lines.Must().BeEmpty();
      [XF] public void its_expressions_are_not_evaluated() => _expressionWasEvaluated.Must().BeFalse();
   }

   public class and_a_logger_with_a_higher_level_of_its_own_logs_at_the_recorders_level : When_a_log_recorder_is_active
   {
      public and_a_logger_with_a_higher_level_of_its_own_logs_at_the_recorders_level() => _logger.WithLogLevel(LogLevel.Error).Debug("below the logger's own level");

      [XF] public void the_line_is_recorded() => RecordedMessages.Must().SequenceEqual(["below the logger's own level"]);
      [XF] public void the_backend_does_not_get_it() => _backend.Captured.Must().BeEmpty();
   }

   public class and_a_logger_with_a_lower_level_of_its_own_logs_below_the_recorders_level : When_a_log_recorder_is_active
   {
      public and_a_logger_with_a_lower_level_of_its_own_logs_below_the_recorders_level() => _logger.WithLogLevel(LogLevel.Trace).Trace("at the logger's own level");

      [XF] public void the_line_is_not_recorded() => _recorder.Lines.Must().BeEmpty();
      [XF] public void the_backend_gets_it() => MessagesOfTheBackend.Must().SequenceEqual(["at the logger's own level"]);
   }

   public class and_an_exception_is_logged : When_a_log_recorder_is_active
   {
      readonly Exception _exception = new InvalidOperationException("boom");
      public and_an_exception_is_logged() => _logger.Warning(_exception, "it failed");

      [XF] public void the_recorded_line_has_the_exception() => _recorder.Lines.Single().Exception.Must().ReferenceEqual(_exception);
   }

   public class and_a_line_without_an_exception_is_logged_outside_any_activity : When_a_log_recorder_is_active
   {
      public and_a_line_without_an_exception_is_logged_outside_any_activity() => _logger.Info("nothing special");

      [XF] public void the_recorded_line_has_no_exception() => _recorder.Lines.Single().Exception.Must().BeNull();
      [XF] public void the_recorded_line_has_no_activity_name() => _recorder.Lines.Single().ActivityName.Must().BeNull();
   }

   public class and_an_activity_at_the_recorders_level_runs : When_a_log_recorder_is_active
   {
      public and_an_activity_at_the_recorders_level_runs()
      {
         using(_logger.StartActivity("overlay show")) _logger.Info("within the activity");
      }

      [XF] public void its_start_the_lines_within_it_and_its_end_are_recorded() =>
         RecordedMessages.Select(it => it.Split(" in ")[0]).Must().SequenceEqual(["activity started", "within the activity", "activity completed"]);

      [XF] public void each_of_these_lines_has_the_name_of_the_activity() => _recorder.Lines.Must(it => it.All(line => line.ActivityName == "overlay show"));
   }

   public class and_a_logged_value_changes_after_it_was_logged : When_a_log_recorder_is_active
   {
      public and_a_logged_value_changes_after_it_was_logged()
      {
         var value = new ValueThatCanChange { Text = "before" };
         _logger.Info($"the value is {value}");
         value.Text = "after";
      }

      [XF] public void the_recorded_message_has_the_value_as_it_was_when_it_was_logged() => RecordedMessages.Must().SequenceEqual(["the value is before"]);

      class ValueThatCanChange
      {
         internal required string Text { get; set; }
         public override string ToString() => Text;
      }
   }

   public class and_lines_are_logged_while_logging_is_suppressed : When_a_log_recorder_is_active, IAsyncLifetime
   {
      bool _expressionWasEvaluated;

      public async ValueTask InitializeAsync() => await CompzeLogger.SuppressLoggingWhileRunningAsync(() =>
      {
         _logger.Error("suppressed");
         _logger.Error($"suppressed {_expressionWasEvaluated = true}");
         return Task.CompletedTask;
      });

      public ValueTask DisposeAsync()
      {
         Dispose(); // xUnit calls only DisposeAsync on a class that has both
         return ValueTask.CompletedTask;
      }

      [XF] public void they_are_not_recorded() => _recorder.Lines.Must().BeEmpty();
      [XF] public void the_expressions_of_an_interpolated_string_are_not_evaluated() => _expressionWasEvaluated.Must().BeFalse();
   }

   public class and_the_lines_are_read_before_another_is_logged : When_a_log_recorder_is_active
   {
      readonly IReadOnlyList<IRecordedLogLine> _linesReadBefore;

      public and_the_lines_are_read_before_another_is_logged()
      {
         _logger.Info("first");
         _linesReadBefore = _recorder.Lines;
         _logger.Info("second");
      }

      [XF] public void the_lines_that_were_read_do_not_change() => _linesReadBefore.Select(it => it.RenderedMessage).Must().SequenceEqual(["first"]);
      [XF] public void reading_the_lines_again_returns_both() => RecordedMessages.Must().SequenceEqual(["first", "second"]);
   }

   public class and_is_then_disposed : When_a_log_recorder_is_active
   {
      readonly bool _expressionWasEvaluated;

      public and_is_then_disposed()
      {
         _logger.Debug("before");
         _recorder.Dispose();
         _logger.Debug($"after {_expressionWasEvaluated = true}");
         _logger.Info("after");
      }

      [XF] public void the_lines_logged_before_can_still_be_read_and_none_is_added() => RecordedMessages.Must().SequenceEqual(["before"]);
      [XF] public void the_backend_gets_the_lines_logged_after() => MessagesOfTheBackend.Must().SequenceEqual(["after"]);
      [XF] public void the_recorders_level_is_no_longer_enabled() => _logger.IsEnabled(LogLevel.Debug).Must().BeFalse();
      [XF] public void the_expressions_of_an_interpolated_string_at_the_recorders_level_are_not_evaluated() => _expressionWasEvaluated.Must().BeFalse();
      [XF] public void disposing_it_again_does_not_throw() => _recorder.Dispose();
   }
}

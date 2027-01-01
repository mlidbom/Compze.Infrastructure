namespace Compze.Internals.Logging.Specifications;

public class When_logging_at_a_level_that_is_not_enabled
{
   public class via_an_interpolated_string_handler : When_logging_at_a_level_that_is_not_enabled
   {
      readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
      readonly ILogger _logger;
      int _expensiveExpressionEvaluationCount;
      int ExpensiveExpression() { _expensiveExpressionEvaluationCount++; return 42; }

      public via_an_interpolated_string_handler()
      {
         _logger = CompzeLogger.For<When_logging_at_a_level_that_is_not_enabled>().WithLogLevel(LogLevel.Warning);
         _logger.Debug($"value is {ExpensiveExpression()}");
         _logger.Info($"value is {ExpensiveExpression()}");
      }

      [XF] public void no_log_call_is_recorded() => _backend.Captured.Must().BeEmpty();
      [XF] public void expressions_inside_the_holes_are_never_evaluated() => _expensiveExpressionEvaluationCount.Must().Be(0);
   }

   public class via_a_plain_string_overload : When_logging_at_a_level_that_is_not_enabled
   {
      readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
      readonly ILogger _logger;
      public via_a_plain_string_overload()
      {
         _logger = CompzeLogger.For<When_logging_at_a_level_that_is_not_enabled>().WithLogLevel(LogLevel.Warning);
         _logger.Debug("disabled debug");
         _logger.Info("disabled info");
      }

      [XF] public void no_log_call_is_recorded() => _backend.Captured.Must().BeEmpty();
   }

   public class via_an_interpolated_string_handler_with_an_exception : When_logging_at_a_level_that_is_not_enabled
   {
      readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
      readonly Exception _exception = new InvalidOperationException("boom");
      int _expensiveExpressionEvaluationCount;
      int ExpensiveExpression() { _expensiveExpressionEvaluationCount++; return 42; }

      public via_an_interpolated_string_handler_with_an_exception()
      {
         var logger = CompzeLogger.For<When_logging_at_a_level_that_is_not_enabled>().WithLogLevel(LogLevel.Warning);
         logger.Trace(_exception, $"value is {ExpensiveExpression()}");
         logger.Debug(_exception, $"value is {ExpensiveExpression()}");
         logger.Info(_exception, $"value is {ExpensiveExpression()}");
      }

      [XF] public void no_log_call_is_recorded() => _backend.Captured.Must().BeEmpty();
      [XF] public void expressions_inside_the_holes_are_never_evaluated() => _expensiveExpressionEvaluationCount.Must().Be(0);
   }

   public class via_a_plain_string_overload_with_an_exception : When_logging_at_a_level_that_is_not_enabled
   {
      readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
      readonly Exception _exception = new InvalidOperationException("boom");

      public via_a_plain_string_overload_with_an_exception()
      {
         var logger = CompzeLogger.For<When_logging_at_a_level_that_is_not_enabled>().WithLogLevel(LogLevel.Warning);
         logger.Trace(_exception, "disabled trace");
         logger.Debug(_exception, "disabled debug");
         logger.Info(_exception, "disabled info");
      }

      [XF] public void no_log_call_is_recorded() => _backend.Captured.Must().BeEmpty();
   }

   public class via_a_template_and_values_overload_with_an_exception : When_logging_at_a_level_that_is_not_enabled
   {
      readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
      readonly Exception _exception = new InvalidOperationException("boom");

      public via_a_template_and_values_overload_with_an_exception()
      {
         var logger = CompzeLogger.For<When_logging_at_a_level_that_is_not_enabled>().WithLogLevel(LogLevel.Warning);
         logger.Trace(_exception, "disabled {0}", ["trace"]);
         logger.Debug(_exception, "disabled {0}", ["debug"]);
         logger.Info(_exception, "disabled {0}", ["info"]);
      }

      [XF] public void no_log_call_is_recorded() => _backend.Captured.Must().BeEmpty();
   }

   public class via_an_interpolated_string_handler_while_logging_is_globally_suppressed : When_logging_at_a_level_that_is_not_enabled, IAsyncLifetime
   {
      int _expensiveExpressionEvaluationCount;
      int ExpensiveExpression() { _expensiveExpressionEvaluationCount++; return 42; }

      readonly CapturingLogBackend _backend = CapturingLogBackend.Install();
      readonly ILogger _logger = CompzeLogger.For<When_logging_at_a_level_that_is_not_enabled>().WithLogLevel(LogLevel.Debug);

      public async ValueTask InitializeAsync()
         => await CompzeLogger.SuppressLoggingWhileRunningAsync(() =>
         {
            _logger.Info($"value is {ExpensiveExpression()}");
            return Task.CompletedTask;
         });

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;

      [XF] public void no_log_call_is_recorded() => _backend.Captured.Must().BeEmpty();
      [XF] public void expressions_inside_the_holes_are_never_evaluated() => _expensiveExpressionEvaluationCount.Must().Be(0);
   }
}

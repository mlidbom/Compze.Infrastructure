using System.Runtime.CompilerServices;

namespace Compze.Internals.Logging;

///<summary>Writes the log lines of one type to the <see cref="CompzeLogger.Backend"/>. Get one from <see cref="CompzeLogger"/>.</summary>
///<remarks>
/// A line is logged only if <see cref="IsEnabled"/> returns true for its level and <see cref="CompzeLogger.LoggingSuppressed"/> is false.<br/>
/// Omit each <c>caller</c>: the compiler passes the name of the member that logs, which becomes <see cref="LogLine.CallerMember"/>.
///</remarks>
public interface ILogger
{
   ///<summary>A logger for the same type, whose lowest enabled level is <paramref name="level"/>, whatever <see cref="CompzeLogger.LogLevel"/> is.</summary>
   ILogger WithLogLevel(LogLevel level);
   ///<summary>Whether <paramref name="level"/> is at least this logger's: the one given to <see cref="WithLogLevel"/>, otherwise <see cref="CompzeLogger.LogLevel"/>.</summary>
   ///<remarks>
   /// Also true while a specification records the lines at <paramref name="level"/> with an <c>ILogRecorder</c> of<br/>
   /// Compze.Internals.Logging.Testing. Lines below this logger's level then go to the recorder, and not to the <see cref="CompzeLogger.Backend"/>.
   ///</remarks>
   bool IsEnabled(LogLevel level);

   ///<summary>Logs <paramref name="message"/> at <see cref="LogLevel.Critical"/>, written literally, braces included.</summary>
   Unit Critical(string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="template"/> at <see cref="LogLevel.Critical"/>, with its <c>{holes}</c> filled by <paramref name="values"/>, in order.</summary>
   Unit Critical(string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs an interpolated string at <see cref="LogLevel.Critical"/>. Its expressions are evaluated only if the line is written.</summary>
   Unit Critical([InterpolatedStringHandlerArgument("")] ref CriticalLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Critical"/>, with <paramref name="message"/> written literally, braces included.</summary>
   Unit Critical(Exception exception, string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Critical"/>, with the <c>{holes}</c> of <paramref name="template"/> filled by <paramref name="values"/>, in order.</summary>
   Unit Critical(Exception exception, string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Critical"/>, with an interpolated string. Its expressions are evaluated only if the line is written.</summary>
   Unit Critical(Exception exception, [InterpolatedStringHandlerArgument("")] ref CriticalLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");

   ///<summary>Logs <paramref name="message"/> at <see cref="LogLevel.Error"/>, written literally, braces included.</summary>
   Unit Error(string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="template"/> at <see cref="LogLevel.Error"/>, with its <c>{holes}</c> filled by <paramref name="values"/>, in order.</summary>
   Unit Error(string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs an interpolated string at <see cref="LogLevel.Error"/>. Its expressions are evaluated only if the line is written.</summary>
   Unit Error([InterpolatedStringHandlerArgument("")] ref ErrorLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Error"/>, with <paramref name="message"/> written literally, braces included.</summary>
   Unit Error(Exception exception, string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Error"/>, with the <c>{holes}</c> of <paramref name="template"/> filled by <paramref name="values"/>, in order.</summary>
   Unit Error(Exception exception, string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Error"/>, with an interpolated string. Its expressions are evaluated only if the line is written.</summary>
   Unit Error(Exception exception, [InterpolatedStringHandlerArgument("")] ref ErrorLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");

   ///<summary>Logs <paramref name="message"/> at <see cref="LogLevel.Warning"/>, written literally, braces included.</summary>
   Unit Warning(string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="template"/> at <see cref="LogLevel.Warning"/>, with its <c>{holes}</c> filled by <paramref name="values"/>, in order.</summary>
   Unit Warning(string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs an interpolated string at <see cref="LogLevel.Warning"/>. Its expressions are evaluated only if the line is written.</summary>
   Unit Warning([InterpolatedStringHandlerArgument("")] ref WarningLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Warning"/>, with <paramref name="message"/> written literally, braces included.</summary>
   Unit Warning(Exception exception, string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Warning"/>, with the <c>{holes}</c> of <paramref name="template"/> filled by <paramref name="values"/>, in order.</summary>
   Unit Warning(Exception exception, string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Warning"/>, with an interpolated string. Its expressions are evaluated only if the line is written.</summary>
   Unit Warning(Exception exception, [InterpolatedStringHandlerArgument("")] ref WarningLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");

   ///<summary>Logs <paramref name="message"/> at <see cref="LogLevel.Info"/>, written literally, braces included.</summary>
   Unit Info(string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="template"/> at <see cref="LogLevel.Info"/>, with its <c>{holes}</c> filled by <paramref name="values"/>, in order.</summary>
   Unit Info(string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs an interpolated string at <see cref="LogLevel.Info"/>. Its expressions are evaluated only if the line is written.</summary>
   Unit Info([InterpolatedStringHandlerArgument("")] ref InfoLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Info"/>, with <paramref name="message"/> written literally, braces included.</summary>
   Unit Info(Exception exception, string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Info"/>, with the <c>{holes}</c> of <paramref name="template"/> filled by <paramref name="values"/>, in order.</summary>
   Unit Info(Exception exception, string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Info"/>, with an interpolated string. Its expressions are evaluated only if the line is written.</summary>
   Unit Info(Exception exception, [InterpolatedStringHandlerArgument("")] ref InfoLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");

   ///<summary>Logs <paramref name="message"/> at <see cref="LogLevel.Debug"/>, written literally, braces included.</summary>
   Unit Debug(string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="template"/> at <see cref="LogLevel.Debug"/>, with its <c>{holes}</c> filled by <paramref name="values"/>, in order.</summary>
   Unit Debug(string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs an interpolated string at <see cref="LogLevel.Debug"/>. Its expressions are evaluated only if the line is written.</summary>
   Unit Debug([InterpolatedStringHandlerArgument("")] ref DebugLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Debug"/>, with <paramref name="message"/> written literally, braces included.</summary>
   Unit Debug(Exception exception, string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Debug"/>, with the <c>{holes}</c> of <paramref name="template"/> filled by <paramref name="values"/>, in order.</summary>
   Unit Debug(Exception exception, string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Debug"/>, with an interpolated string. Its expressions are evaluated only if the line is written.</summary>
   Unit Debug(Exception exception, [InterpolatedStringHandlerArgument("")] ref DebugLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");

   ///<summary>Logs <paramref name="message"/> at <see cref="LogLevel.Trace"/>, written literally, braces included.</summary>
   Unit Trace(string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="template"/> at <see cref="LogLevel.Trace"/>, with its <c>{holes}</c> filled by <paramref name="values"/>, in order.</summary>
   Unit Trace(string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs an interpolated string at <see cref="LogLevel.Trace"/>. Its expressions are evaluated only if the line is written.</summary>
   Unit Trace([InterpolatedStringHandlerArgument("")] ref TraceLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Trace"/>, with <paramref name="message"/> written literally, braces included.</summary>
   Unit Trace(Exception exception, string message, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Trace"/>, with the <c>{holes}</c> of <paramref name="template"/> filled by <paramref name="values"/>, in order.</summary>
   Unit Trace(Exception exception, string template, object?[] values, [CallerMemberName] string caller = "");
   ///<summary>Logs <paramref name="exception"/> at <see cref="LogLevel.Trace"/>, with an interpolated string. Its expressions are evaluated only if the line is written.</summary>
   Unit Trace(Exception exception, [InterpolatedStringHandlerArgument("")] ref TraceLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");
}

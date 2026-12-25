using Compze.Internals.Logging._private;

namespace Compze.Internals.Logging;

// ReSharper disable UnusedMember.Global : These functions are very useful for debugging but only used occasionally. Let's keep them around for now.
// ReSharper disable UnusedType.Global

///<summary>The members of <see cref="ILogger"/> that build on its others.</summary>
public static class ILoggerMI
{
   extension(ILogger @this)
   {
      ///<summary>Logs at <see cref="LogLevel.Trace"/>.</summary>
      public ILevelLogger Trace() => new TraceLogger(@this);
      ///<summary>Logs at <see cref="LogLevel.Debug"/>.</summary>
      public ILevelLogger Debug() => new DebugLogger(@this);
      ///<summary>Logs at <see cref="LogLevel.Info"/>.</summary>
      public ILevelLogger Info() => new InfoLogger(@this);
      ///<summary>Logs at <see cref="LogLevel.Warning"/>.</summary>
      public ILevelLogger Warning() => new WarningLogger(@this);
      ///<summary>Logs at <see cref="LogLevel.Error"/>.</summary>
      public ILevelLogger Error() => new ErrorLogger(@this);
      ///<summary>Logs at <see cref="LogLevel.Critical"/>.</summary>
      public ILevelLogger Critical() => new CriticalLogger(@this);

      ///<summary>Starts an <see cref="IActivityScope"/> for a named process: begins a <see cref="System.Diagnostics.Activity"/>, logs "activity started", and makes the activity ambient so every subsequent log line — from any logger, across awaits and threads — is tagged with its name and id until the scope is disposed.</summary>
      public IActivityScope StartActivity(string activityName, LogLevel level = LogLevel.Debug) => IActivityScope.Start(@this, activityName, level);
   }
}

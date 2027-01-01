using System.Diagnostics;

namespace Compze.Internals.Logging._private;

///<summary>Why an activity failed, as <see cref="IActivityScope.Fail(Exception)"/> or <see cref="IActivityScope.Fail(string)"/> was told.</summary>
abstract class ActivityFailure
{
   ///<summary>The description of the underlying <see cref="Activity"/>'s <see cref="ActivityStatusCode.Error"/> status.</summary>
   public abstract string StatusDescription { get; }

   ///<summary>Logs that the activity failed after <paramref name="elapsedMs"/>, and why.</summary>
   public abstract Unit LogTo(ILevelLogger log, double elapsedMs, string caller);

   public sealed class WithException : ActivityFailure
   {
      readonly Exception _exception;
      public WithException(Exception exception) => _exception = exception;

      public override string StatusDescription => _exception.Message;

      public override Unit LogTo(ILevelLogger log, double elapsedMs, string caller)
      {
         // The locals' names become the names of the log line's properties.
         var failureType = _exception.GetType().Name;
         var failureMessage = _exception.Message;
         return log.Log($"activity failed after {elapsedMs:F1}ms: {failureType}: {failureMessage}", caller);
      }
   }

   public sealed class WithReason : ActivityFailure
   {
      readonly string _reason;
      public WithReason(string reason) => _reason = reason;

      public override string StatusDescription => _reason;

      public override Unit LogTo(ILevelLogger log, double elapsedMs, string caller)
      {
         var reason = _reason; // The local's name becomes the name of the log line's property.
         return log.Log($"activity failed after {elapsedMs:F1}ms: {reason}", caller);
      }
   }
}

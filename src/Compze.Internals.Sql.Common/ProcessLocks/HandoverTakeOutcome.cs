namespace Compze.Internals.Sql.Common.ProcessLocks;

///<summary>The result of <see cref="IDatabaseProcessLocks.TryTakeWithHandoverAsync"/>. On success, dispose<br/>
/// <see cref="Hold"/> to release the lock. On rejection, <see cref="RequestDuration"/> indicates whether this<br/>
/// process requested a handover and how long the request was pending.</summary>
public sealed class HandoverTakeOutcome
{
   internal HandoverTakeOutcome() {}

   internal static HandoverTakeOutcome RejectedAfterRequest(TimeSpan requestDuration) => new() { RequestDuration = requestDuration };

   internal static HandoverTakeOutcome RejectedWhileAnotherRequestPending { get; } = new();

   ///<summary>The acquired lock, or null if the attempt was rejected.</summary>
   public IDatabaseProcessLockHold? Hold { get; internal init; }

   ///<summary>How long this process requested a handover before its attempt was rejected.<br/>
   /// Null on success or if another request prevented this process from making its own.</summary>
   public TimeSpan? RequestDuration { get; private init; }
}

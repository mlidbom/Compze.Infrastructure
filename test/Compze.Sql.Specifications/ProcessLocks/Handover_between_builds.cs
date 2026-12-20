using Compze.DependencyInjection;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Must;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.Threading;
using Xunit;

namespace Compze.Sql.Specifications.ProcessLocks;

///<summary>Builds on either side of the handover API rename must recognize each other's requests.<br/>
/// The earlier build's lock key and purpose are literal here so a change to the stored text fails the specification.</summary>
public class Handover_between_builds : BuildsSharingADomainDatabase
{
   const string LockName = "Orders";
   const string RequestLockName = "Asking for Orders";
   const string RequestPurpose = "running Orders, once its holder lets go of it";

   [EachSqlLayerTheory] public async Task a_rejected_attempt_records_the_request_under_the_earlier_builds_key_and_releases_it()
   {
      var locks = ABuild().RootResolver.Resolve<IDatabaseProcessLocks>();
      await using var holder = await locks.TryTakeAsync(LockName, "processing orders", WaitTimeout.Zero, onLockLost: _ => {});
      holder.Must().NotBeNull();

      var token = TestContext.Current.CancellationToken;
      var outcome = await locks.TryTakeWithHandoverAsync(LockName, "running Orders", WaitTimeout.Zero, onLockLost: _ => {}, token);

      outcome.Hold.Must().BeNull();
      outcome.RequestDuration.HasValue.Must().BeTrue();
      (await locks.FindRecordedHolderAsync(RequestLockName))!.Must().Contain($"for {RequestPurpose}, by ");
      (await locks.FindHandoverRequesterAsync(LockName, token)).Must().BeNull();
   }

   [EachSqlLayerTheory] public async Task a_holder_detects_a_request_from_the_earlier_build()
   {
      var locks = ABuild().RootResolver.Resolve<IDatabaseProcessLocks>();
      await using var request = await locks.TryTakeAsync(RequestLockName, RequestPurpose, WaitTimeout.Zero, onLockLost: _ => {});
      request.Must().NotBeNull();

      var requester = await locks.FindHandoverRequesterAsync(LockName, TestContext.Current.CancellationToken);

      requester!.Must().Contain($"for {RequestPurpose}, by ");
   }
}

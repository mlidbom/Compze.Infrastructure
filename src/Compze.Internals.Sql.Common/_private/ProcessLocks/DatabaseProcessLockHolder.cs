using System.Diagnostics;
using Compze.Internals.Contracts;
using Compze.Internals.Sql.Common._internal.ProcessLocks;
using Compze.Internals.Sql.Common.ProcessLocks;

namespace Compze.Internals.Sql.Common._private.ProcessLocks;

///<summary>How the holder of a lock of <see cref="IDatabaseProcessLocks"/> describes itself, in the holder record that<br/>
/// <see cref="IDatabaseProcessLocks.FindRecordedHolder"/> reads: what it holds the lock for, which process it is, on which machine, and since when.<br/>
/// The same form as Compze.Threading.Interprocess's <c>IProcessLock</c> gives its holders.</summary>
static class DatabaseProcessLockHolder
{
   static readonly string ThisProcess = DescribeThisProcess();

   ///<summary>This process, as the holder of a lock it takes now for <paramref name="purpose"/>.</summary>
   internal static string DescribeCurrentHolder(string purpose)
   {
      Argument.Assert(!string.IsNullOrWhiteSpace(purpose), () => "Specify the purpose of the database process lock so callers can diagnose rejected attempts.");
      var description = $"for {purpose}, by {ThisProcess}, since {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}";
      return description.Length <= DatabaseProcessLockHolderSchemaStrings.HolderLength ? description : description[..DatabaseProcessLockHolderSchemaStrings.HolderLength];
   }

   ///<summary>Asserts that <paramref name="lockName"/> can name a lock: the holder table's key holds it.</summary>
   internal static void ValidateLockName(string lockName) =>
      Argument.Assert(!string.IsNullOrWhiteSpace(lockName) && lockName.Length <= DatabaseProcessLockHolderSchemaStrings.LockNameLength,
                      $"A database process lock's name must be at most {DatabaseProcessLockHolderSchemaStrings.LockNameLength} characters long: \"{lockName}\".");

   static string DescribeThisProcess()
   {
      using var thisProcess = Process.GetCurrentProcess();
      return $"process {thisProcess.Id} ({thisProcess.ProcessName}) on {Environment.MachineName}";
   }
}

using System.Diagnostics;

namespace Compze.Internals.SystemBX.DiagnosticsBX._private;

static class ProcessBX
{
   extension(Process @this)
   {
      internal ProcessIdentity? Identity
      {
         get
         {
            try
            {
               return new ProcessIdentity(@this.Id, @this.StartTime);
            }
            //bug: Windows refuses to tell an ordinary program the start time of a process of the system: Process.StartTime then throws a
            //     Win32Exception, "Access is denied", which reaches the caller of ProcessIdentity.IsCurrentlyRunning. It happens once Windows
            //     has given the id of a process that has ended to such a process.
            catch(InvalidOperationException) //The process has exited.
            {
               return null;
            }
         }
      }
   }
}

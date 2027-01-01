namespace Compze.Internals.Logging._internal;

///<summary>Gets each line logged at its <see cref="Level"/> or above while it is among the <see cref="ActiveLogRecorders"/>, beside the <see cref="CompzeLogger.Backend"/>.</summary>
interface ILogLineRecorder
{
   ///<summary>The lowest level of the lines it gets. It must not change while the recorder is active.</summary>
   LogLevel Level { get; }

   ///<summary>Called on whichever thread logged the <paramref name="line"/>, so several threads may call it at once.</summary>
   void Record(LogLine line);
}

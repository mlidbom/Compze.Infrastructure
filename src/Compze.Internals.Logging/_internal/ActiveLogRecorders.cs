using System.Collections.Immutable;
using Compze.Internals.Logging._private;

namespace Compze.Internals.Logging._internal;

///<summary>The <see cref="ILogLineRecorder"/>s that get the lines the process logs, beside the <see cref="CompzeLogger.Backend"/>.</summary>
static class ActiveLogRecorders
{
   ///<summary>Null while no recorder is active, as in production, where this is all that a logger reads here.</summary>
   static LogLineRecorderSet? _current;

   ///<summary>Whether any active recorder gets the lines at <paramref name="level"/>.</summary>
   internal static bool IsRecording(LogLevel level) => Volatile.Read(ref _current) is {} current && current.IsRecording(level);

   ///<summary>Passes <paramref name="line"/> to each active recorder that gets the lines at its level.</summary>
   internal static void Record(LogLine line) => Volatile.Read(ref _current)?.Record(line);

   internal static void Add(ILogLineRecorder recorder) => ImmutableInterlocked.Update(ref _current, it => it?.With(recorder) ?? new LogLineRecorderSet([recorder]));
   internal static void Remove(ILogLineRecorder recorder) => ImmutableInterlocked.Update(ref _current, it => it?.Without(recorder));
}

using System.Runtime.CompilerServices;

namespace Compze.Internals.Logging;

public interface ILevelLogger
{
   bool IsEnabled();
   Unit Log(string message, [CallerMemberName] string caller = "");
   Unit Log([InterpolatedStringHandlerArgument("")] ref LevelLogInterpolatedStringHandler handler, [CallerMemberName] string caller = "");
}

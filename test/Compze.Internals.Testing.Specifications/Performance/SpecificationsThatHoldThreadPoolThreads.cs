using Compze.Internals.Testing.Performance;
using Xunit;

namespace Compze.Internals.Testing.Specifications.Performance;

///<summary>The specifications that hold thread-pool threads until the pool has added enough of them, as <see cref="StopwatchBX.TimeExecutionThreaded"/><br/>
/// does before it times anything. They run with no other specification beside them: on a machine with few processors, one<br/>
/// that needs a pool thread meanwhile waits for seconds.</summary>
[CollectionDefinition(nameof(SpecificationsThatHoldThreadPoolThreads), DisableParallelization = true)]
public class SpecificationsThatHoldThreadPoolThreads;

# Compze.Internals.Logging.Testing

For specifications of code that logs through [Compze.Internals.Logging](https://www.nuget.org/packages/Compze.Internals.Logging):
`ILogRecorder` records what the process logs while a specification runs.

## Usage

```csharp
using var log = ILogRecorder.Start(LogLevel.Warning);

await client.ConnectAsync(unreachableAddress);

log.Lines.Must(it => it.Any(line => line.Level == LogLevel.Warning && line.RenderedMessage.Contains(unreachableAddress)));
```

Each line has its `Level`, its `RenderedMessage`, its `Exception`, and the `ActivityName` of the activity it was logged within.

- **The log itself stays as it is.** `CompzeLogger.Backend` and `CompzeLogger.LogLevel` don't change, and the backend gets
  exactly the lines that it gets without a recorder.
- **The recorder's level alone decides what it records:** every line at that level or above, also those below
  `CompzeLogger.LogLevel`. What is logged within `CompzeLogger.SuppressLoggingWhileRunningAsync` isn't recorded.
- **Any number of recorders can be active at once,** each with a level of its own. Disposing one doesn't affect the others.

### Specifications that run in parallel

A recorder records what the entire process logs, on every thread, not only what the specification that started it causes. So
a specification that runs beside others finds its own lines by something unique in them, such as the address above. One that
can't, such as one that specifies that nothing at all is logged, must run alone.

## License

Apache-2.0

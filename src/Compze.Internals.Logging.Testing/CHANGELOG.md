# Changelog

All notable changes to Compze.Internals.Logging.Testing will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## 0.82.0-alpha

- **New: `ILogRecorder` records what the process logs while a specification runs:**

  ```csharp
  using var log = ILogRecorder.Start(LogLevel.Warning);
  await client.ConnectAsync(unreachableAddress);
  log.Lines.Must(it => it.Any(line => line.RenderedMessage.Contains(unreachableAddress)));
  ```

  Unlike an `ILogBackend` of your own that you assign to `CompzeLogger.Backend` meanwhile, it leaves the log itself as it is, it
  gets lines below `CompzeLogger.LogLevel` without changing that level, and any number of recorders can be active at once.
- Requires exactly Compze.Internals.Logging 0.82.0-alpha. Every later version, too, requires exactly the version of
  Compze.Internals.Logging that it is released with, so raise the two together.

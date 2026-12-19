# C# code-intelligence MCP bindings for Compze.Infrastructure

- **dotnet-analysis-and-refactoring:** pass the absolute solution path in `solutionName`,
  `C:/Dev/Compze.Infrastructure/Compze.Infrastructure.slnx` in Magnus's checkout, or your worktree's: several solutions are usually
  open, and without it a call errors or answers from the wrong one.
- **jetbrains-rider:** pass `rootFolder`, the repository root, when several solutions are open.

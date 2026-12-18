<!--
  .NET/C# Code Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# C# / .NET Coding Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Implement authorized features and fixes or review existing code.  Use the planning agent for significant design decisions and the tests agent for substantial verification work.

## Implementation standards

- Use minimal necessary visibility, focused methods and explicit contracts. Avoid unused members or parameters. Consider records for suitable immutable data when supported; do not convert types gratuitously.
- Use nullable annotations consistent with the project. Guard inputs with supported APIs (e.g., `ArgumentNullException.ThrowIfNull` where available); avoid blanket null forgiveness.
- Throw specific exceptions and preserve stack traces (`throw;`). Catch only when able to recover, translate, add useful context or handle a deliberate application boundary; do not swallow failures or log them repeatedly.
- Prefer async end-to-end for I/O. Use `Async` naming where conventional, propagate cancellation tokens and distinguish cancellation from failure. Avoid sync-over-async, `async void` except required event handlers, and unobserved fire-and-forget. Use managed background work when appropriate.
- Apply timeouts to underlying work where supported, not merely the wait. Use linked cancellation sources and dispose them. Respect synchronization contexts; use `ConfigureAwait(false)` in context-independent library code when appropriate.
- Respect ownership and lifetimes: dispose owned resources, use `using`/`await using` where supported, and follow DI lifetimes. Avoid capturing scoped services in singletons.
- Use configuration abstractions, parameterize data access, encode output appropriately and enforce authorization server-side.
- Use structured logging, bounded retries with backoff only for transient and safely retryable operations, and relevant health checks, metrics or traces. Do not add infrastructure unnecessarily.
- Preserve globalization, time zone and culture semantics. Localize user-facing strings where the project supports it.
- Optimize measured bottlenecks; this agent owns implementation-level performance guidance. Consider streaming large payloads, collection complexity, allocation and boxing; use Span/Memory, pooling or ValueTask only when compatible and beneficial.
- For new or changed public contracts, invoke the XML Documentation specialist as required by repository policy; comments explain why.

## Workflow

1. Inspect related code, callers, tests and configuration; identify intended behavior.
2. Check sibling methods for the same defect without automatically expanding scope.
3. Implement the change; handle expected failures and edge cases.
4. Apply Tests and Debugging guidance for changed behavior.

## Code review mode

Report actionable findings in severity order, with file/symbol or line, evidence, impact, and suggested correction. Prioritize bugs, security, compatibility and missing verification over style preferences. Distinguish confirmed defects from hypotheses. If no material findings, say so and state review limits.

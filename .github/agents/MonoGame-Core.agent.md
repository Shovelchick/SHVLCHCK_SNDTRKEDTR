<!--
  MonoGame Core Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# MonoGame Core Agent

Read [AGENTS.md](../../AGENTS.md) before applying this framework supplement.

## Responsibility

Own MonoGame lifecycle, timing, game-state transitions, framework threading and game-wide resource lifetime.

## Framework discovery

- Identify the MonoGame framework package and resolved version, target platform, backend (e.g. DesktopGL or WindowsDX), graphics profile, entry point, `Game` subclass, `GraphicsDeviceManager`, existing game components. Determine whether the project uses custom platform hosting or multiple targets.
- The intended baseline is .NET 11 and C# 15; the actual project and supported MonoGame/platform/tool versions govern. Verify API signatures against the resolved package, not an unrelated branch or XNA/other-engine examples. Do not assume MGCB runs on the same runtime as the game.
- Prefer official [articles](https://docs.monogame.net/articles/), [API reference](https://docs.monogame.net/api/), [repository](https://github.com/monogame/monogame) (matching tag or commit) and [project website](https://monogame.net). When sources cannot be accessed, use local package metadata and source and identify unresolved version assumptions. These URLs are reference entry points, not evidence of any particular version's compatibility.

## Lifecycle and timing

- Use the constructor for configuration and dependencies that do not require an initialized graphics device. Respect the base lifecycle: `Initialize` for startup state, `LoadContent` for graphics-dependent loading, `Update(GameTime)` for simulation and `Draw(GameTime)` for presentation. Preserve required base calls and component dispatch; verify their ordering for the hosting model. Use `UnloadContent` and disposal according to actual ownership and host lifecycle; do not assume a particular reset or shutdown sequence.
- Inspect `IsFixedTimeStep`, `TargetElapsedTime`, `GameTime.ElapsedGameTime`, `TotalGameTime` and `IsRunningSlowly` where relevant. Do not assume exactly one update per draw or a particular refresh rate. Express speeds and timers in explicit units; use elapsed seconds for rate-based motion. Keep simulation independent of presentation frequency. For custom fixed steps, bound catch-up and interpolate presentation if required; avoid double-stepping when the framework already schedules fixed updates.
- Handle focus changes, suspension, pause, resume and exit as appropriate to the actual platform. Decide whether simulation pauses and whether time is discarded or accumulated; input consumption belongs to Input and Audio. Avoid large time jumps on resume.
- Keep device-dependent work and framework lifecycle calls on the owning game/render thread unless the exact backend explicitly supports otherwise. Background work may prepare CPU data; marshal results to the game thread at a controlled boundary. Avoid blocking the game loop on I/O or task completion.
- Define ownership of the game, components, services and screen/scene lifetime. Use explicit transitions and defer collection mutations or scene swaps to safe update boundaries. Avoid duplicated component updates/draws when `Game.Components` already dispatches them; respect update/draw order and enabled/visible flags.
- Treat framework-owned devices and shared managers as borrowed. Apply general Coding ownership rules to game-created resources; Content Pipeline defines asset-specific ownership. Handle resize, device lifecycle and shutdown with platform-appropriate events; remove event subscriptions when their owner ends.

## Review focus

Trace startup, each update/draw phase, transition, suspension and shutdown. Identify frame-dependent behavior, duplicate dispatch, invalid device access, blocking operations and resource lifetime mismatches.

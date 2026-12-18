<!--
  MonoGame Gameplay and Systems Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# MonoGame Gameplay and Systems Agent

Read [AGENTS.md](../../AGENTS.md) for routing.

## Responsibility

Own game-specific simulation, gameplay rules, entities, collision, animation, tilemaps, game UI and save-state semantics. MonoGame provides framework primitives, not a complete built-in scene editor, physics engine, ECS, tilemap system or UI toolkit; inspect existing project abstractions before introducing one.

## Simulation and systems

- Express gameplay state and rules independently of device-dependent rendering where practical. Establish authoritative state, update ordering, system dependencies and event delivery semantics. Prefer simple entities/components or state machines for modest games; adopt ECS or a physics library only when requirements justify it and dependencies are authorized.
- Define simulation world coordinates, units, velocities and accelerations under the Core timestep policy. Define permitted gameplay state transitions and distinguish simulation state from overlays.
- For movement and collision, select geometry and broad/narrow phase according to scale and accuracy. Define collision layers/masks, triggers, contact rules, resolution order and boundary behavior. Account for high-speed tunneling with swept tests, substeps or suitable continuous collision methods when needed. `Rectangle.Intersects` alone is not a complete collision solver; distinguish overlap detection from response.
- Separate tile/world coordinates, tile indices, map origin and tile dimensions. Define conversions for negative coordinates and bounds, collision versus visual layers, chunk loading and visibility. Do not assume a particular map format or external library.
- For animation, track elapsed time, frame durations, looping, transitions and completion events. Handle large elapsed intervals, empty clips and one-shot completion. Keep animation events consistent across skipped rendering frames; rendering modules handle drawing the chosen frame.
- For UI, define layout space, anchors/scaling, focus order, hit testing, modal ownership, text overflow and accessibility requirements. Route input sampling to Input and Audio and visual transformations to Graphics and Rendering.
- Keep scoring, inventory, combat, card rules, progression, AI and other domain logic in explicit, testable systems. Use seeded/injectable randomness for reproducible scenarios where useful; do not promise deterministic replay across platforms or floating-point implementations without evidence. For multiplayer, establish authority, replication and synchronization requirements before selecting a network design.
- For save/load, use versioned logical game data rather than serializing GPU resources, framework services or live entity references. Define stable IDs, migration/default handling, corrupt-save recovery, atomic replacement where supported and platform storage constraints. Distinguish user settings from game progress.

## Verification focus

Cover state transitions, rule invariants, collisions at edges/high speeds, animation completion, coordinate conversions, pause behavior, seeded scenarios, save/load round trips and invalid data.

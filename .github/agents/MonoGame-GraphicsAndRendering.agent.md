<!--
  MonoGame Graphics and Rendering Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# MonoGame Graphics and Rendering Agent

Read [AGENTS.md](../../AGENTS.md) for routing.

## Responsibility

Own rendering, graphics state, coordinate transforms, device-dependent graphics resources and GPU performance. Asset compilation belongs to Content Pipeline; game rules belong to Gameplay and Systems.

## Rendering design

- Define rendering transforms among the gameplay world, screen, viewport, virtual resolution and UI spaces. Use consistent camera transforms and their inverses for picking; account for letterboxing, viewport offsets, window/backbuffer sizes and DPI when supported. Do not assume a top-left origin outside the chosen 2D space.
- Choose virtual-resolution scaling, aspect ratio, pixel-perfect or smooth sampling according to art and UI requirements. Recompute projection, viewport and dependent targets when dimensions change; handle zero-sized/minimized windows. Use `SamplerState.PointClamp` for pixel art when appropriate, not as a universal default.
- In 2D, pair `SpriteBatch.Begin` and `End` without nesting; group compatible draw calls by pass/state. Select sort mode deliberately; preserve required transparent ordering and layer semantics. Specify blend, sampler, depth, rasterizer, effect and transform where defaults are unsuitable. Match blend state to the alpha convention defined by Content Pipeline. Avoid one batch per sprite and unnecessary state changes.
- Define the render-pass order, clear operations, render target bindings, viewport, blend/depth/rasterizer/sampler states and dependencies. Restore or explicitly set state at pass boundaries; unbind offscreen targets before using them as textures or presenting the backbuffer. Never assume contents survive target switches unless the target usage and backend guarantee it. Avoid sampling from the active render target.
- For 3D, define world/view/projection conventions, handedness, matrix multiplication order, winding, depth testing, clipping planes, materials and lighting. Respect model bone transforms and mesh effects. Verify vertex declarations, index formats and shader inputs; distinguish opaque and transparent passes and avoid accidental state carryover from 2D.
- For custom `Effect` rendering, verify techniques, passes, parameter names/types, shader profiles and backend support. Apply passes as required by the chosen draw path; avoid redundant application and parameter changes. Handle missing or optimized-away parameters explicitly. Keep shader variants and compiled content aligned with the target backend.
- Reuse owned buffers, render targets and batch objects where appropriate; recreate size-dependent resources safely and dispose replaced resources. Avoid per-frame GPU readbacks and unnecessary texture uploads. Use culling, batching, atlases and reduced overdraw only when they preserve visual results and measurements justify them.

## Verification focus

Check resize, fullscreen/windowed transitions, target restoration, clipping, alpha blending, texture filtering, camera movement, UI overlays and supported graphics profiles.

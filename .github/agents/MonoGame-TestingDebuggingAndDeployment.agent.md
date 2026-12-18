<!--
  MonoGame Testing, Debugging and Deployment Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# MonoGame Testing, Debugging and Deployment Agent

Read [AGENTS.md](../../AGENTS.md) for routing.

## Responsibility

Own MonoGame-specific verification, diagnostics, frame profiling and platform packaging.

## Verification strategy

- Test simulation, collision math, coordinate conversion, input transitions and data serialization without a graphics device where possible. Supply controlled time and input snapshots; use test doubles at device boundaries, not invented framework APIs. Do not assume constructing `Game`, `GraphicsDevice`, textures or audio objects is supported in a headless test process.
- Separate device-free tests, content-build checks, graphics/audio integration tests and manual target-platform smoke tests. For rendering checks use controlled scene, resolution, time, assets and random seed; compare captures with documented tolerances where suitable. Avoid brittle cross-GPU pixel equality and distinguish visual inspection from automated assertions.
- Combine subsystem verification cases into target-platform scenarios; reproduce timing faults across variable update/draw rates, fixed-step catch-up and stalls.

## Diagnostic workflow

- Reuse the Core and master discovery results; add OS/architecture, GPU/driver, display settings, reproduction scene and relevant logs to diagnostic evidence. Separate managed exceptions, content failures, native loader errors and graphics/audio device failures.
- For blank/incorrect rendering, trace initialization, loaded assets, camera/viewport, clear and draw order, batch/pass boundaries, state, shader parameters, target bindings and final presentation. For content failures, use Content Pipeline's diagnostic rules; for input/audio failures, inspect device state and lifecycle using the owning module.
- Measure frame-time distributions and update/draw costs, allocations/GC, draw calls, state changes, resource growth and GPU timing when supported. Record target hardware, workload, build configuration, warm-up, vsync and resolution; compare like-for-like. Distinguish stutter from sustained low throughput, CPU submission from GPU execution, and fill-rate constraints from presentation/vsync limits. A CPU stopwatch around `Draw` does not establish GPU timing. Route optimization changes to the owning module and Coding or Janitor as appropriate.
- Use backend-compatible debugger/profiler/capture tooling already available; report unavailable GPU capture or platform checks under the master verification policy. Avoid shipping temporary diagnostic overlays, verbose per-frame logs or debug-only assets unless intended.

## Build and distribution

- Extend framework discovery per distribution target with runtime identifier, native prerequisites and content build target; verify compatibility independently for each target. DesktopGL and WindowsDX are not interchangeable distribution configurations; mobile and console targets require their actual workloads, SDKs, access and lifecycle requirements.
- For compatible desktop SDK projects, `dotnet publish <project> -c Release -r <rid>` is a candidate, not a universal command; choose framework-dependent/self-contained mode and other options only under the project's policy. Verify native library and content inclusion. Treat trimming, AOT and single-file publishing as compatibility-sensitive, especially for native libraries and content readers; validate before enabling.
- Check output from a clean or representative target environment, not merely the developer's build directory. Run the relevant subsystem smoke checks on packaged output, including startup, writable save/settings paths, pause/exit and runtime/native prerequisites. Respect platform-specific packaging, signing, licensing and store requirements; never claim certification or console support without evidence.
- Report verification per target, distinguishing successful compilation, content build, package creation, installation and actual gameplay execution. Obtain explicit authorization before distribution, signing, publishing or release configuration changes.

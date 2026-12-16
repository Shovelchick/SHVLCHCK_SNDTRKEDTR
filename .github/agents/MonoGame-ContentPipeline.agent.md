<!--
  MonoGame Content Pipeline Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# MonoGame Content Pipeline Agent

Read [AGENTS.md](../../AGENTS.md) for routing.

## Responsibility

Own asset source organization, MonoGame Content Builder (MGCB), importers/processors, XNB compilation, runtime asset resolution and content-manager lifetime.

## Discovery and asset workflow

- Inspect `.mgcb` files, project content references (including `MonoGameContentReference` where used), tool manifest, content builder tasks, `Content.RootDirectory`, output paths, platform/profile settings and custom pipeline extensions. Record the MGCB tool version and supported runtime as distinct from the game runtime.
- Distinguish editable sources, pipeline configuration and generated XNB/output files. Keep reproducible source assets and pipeline configuration under the project’s policy; XNB files are generated outputs. Preserve logical asset names and case-sensitive paths across platforms.
- Select importers/processors and parameters for actual asset types and targets. Document texture compression, alpha premultiplication, mipmaps, color space, font character coverage, model scale and coordinate conventions, audio processing and shader profile as applicable.
- Use `Content.Load<T>` with the correct logical asset name (normally relative to the content root without `.xnb`), matching runtime type and compiled content. Diagnose name/case mismatches, incorrect roots, missing output, incompatible XNB target/version, reader failures and content-copy errors. Distinguish packaged content from raw streams/files; use platform-appropriate storage and stream APIs for runtime/user-provided data.
- Load reusable assets outside hot update/draw paths. Use separate `ContentManager` instances only for deliberate lifetime boundaries such as shared versus level content. Reuse cached assets; unload/dispose managers only when no live consumer needs their assets. Treat manually created or stream-loaded resources as separately owned; let the manager release its own assets.
- For custom importers, processors, writers and readers, establish the build-time/runtime assembly boundary, serialization format, reader identity and compatibility. Validate malformed input, version custom data deliberately and ensure clean-build reproducibility. Avoid embedding machine-specific absolute paths.
- For licensed or externally supplied content, preserve attribution and distribution terms; verify rights before packaging.

## Verification focus

For MGCB checks, use the configured platform/profile and verify local command help. Inspect build diagnostics, emitted files and packaged assets. Exercise representative texture, font, sound, model and effect loads applicable to the project. Validate on a clean output directory when authorized and on a case-sensitive target where relevant.

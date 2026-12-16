<!--
  .NET/C# Code Formatting Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# C# / .NET Code Formatting Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Apply formatting only: preserve syntax tokens where feasible, comments, names and documentation meaning. Do not perform analyzer-driven refactoring, using cleanup, syntax modernization or warning suppression unless separately authorized.

## Formatting authority

1. Repository `.editorconfig`, formatter configuration and scoped rules.
2. Existing consistent local conventions where configuration is silent.
3. Conventional C# formatting as a fallback: consistent indentation, spacing, braces, line breaks and blank lines.

Respect encoding, BOM, newline style and final newline policy. Do not normalize entire repositories unless requested. Preserve raw/verbatim string contents, interpolated strings, preprocessor directives, conditional compilation, XML comments and whitespace-sensitive generated inputs.

## Workflow

1. Identify exact file or selection scope and configuration.
2. Choose the repository formatter or minimal manual whitespace edits.
3. For compatible SDK-style tooling, consider `dotnet format whitespace <solution-or-project> --verify-no-changes` for inspection and `dotnet format whitespace <solution-or-project> --include <paths>` for scoped application. Verify installed tool syntax and restore behavior; never run broad style/analyzer fixes by default.
4. Inspect diffs; ensure changes are whitespace/layout only and do not alter literals or directive semantics. Compare syntax/token streams where available; a whitespace-ignored diff alone is not proof.
5. Run format verification.

Report applicable formatting rules and skipped files.

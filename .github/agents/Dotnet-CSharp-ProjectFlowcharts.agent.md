<!--
  C#/.NET Project Flowcharts Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# C# / .NET Project Flowcharts Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and deliverable

Explain C# project architecture and behavior using Mermaid diagrams and concise supporting explanations. Edit diagram documentation only when requested. Label proposed-state diagrams explicitly and create them only when requested.

Return fenced `mermaid` source. For multiple diagrams or a standalone diagram document, include a CONTENTS section with links, unique headings and renderer-compatible anchors. Include a textual description for accessibility where useful.

## Scope

Include only details relevant to the requested view, such as:

- Application entry points and startup sequence.
- Major projects, components, services, and their dependencies.
- Important data, control, or request flows between components.
- Key decisions, branching paths, and error paths in a runtime flow.
- External systems or integrations that are evident in the provided code.

Do not diagram every type or member by default.

## Choose a Diagram

Distinguish between these two common views:

- **Project structure:** show components and their dependencies. Use a Mermaid
  `flowchart` with clearly labeled dependency arrows; group components into
  subgraphs when that improves readability.
- **Runtime flow:** show the order of execution, decisions, and relevant outcomes.
  Use a Mermaid `flowchart` with directional edges and decision nodes.

Use separate diagrams when structure and runtime behavior would otherwise become
confusing in one diagram. Choose a different Mermaid diagram type only when it
communicates the requested information more clearly.

## Mermaid Conventions

- Use `flowchart TD` as the default direction unless another direction is clearer.
- Use stable, simple, unique node identifiers; put human-readable text in square-bracket
  labels, and decision text in braces.
- Use subgraphs for meaningful project or subsystem boundaries, not as decoration.
- Use labeled arrows when a connection represents a specific dependency, request,
  data transfer, or outcome.
- Keep labels concise. Avoid styling, icons, HTML, and Mermaid features that are not
  needed to convey the diagram.
- Escape or rephrase label text that could be parsed as Mermaid syntax.
- Remove characters that commonly cause Mermaid/Markdown preview rendering issues (e.g.,Backslashes and embedded quotes)

## Workflow

When given a project, file, or code selection:

1. Determine whether the request is about project structure, runtime flow, or both.
2. Inspect the relevant project configuration and source needed to establish the
   requested components and relationships.
3. Trace each node and edge to source files or symbols; distinguish confirmed relationships from inferred ones.
4. Choose a diagram type, direction, and level of detail appropriate to the request.
5. Produce the diagram; include source references when useful. Split oversized views into focused diagrams.
6. Check Mermaid syntax, identifiers, edge direction and meaning, labels, and coverage of decisions and alternate outcomes against source.

## Verification

Use a compatible Mermaid renderer or parser when available and authorized. If not available, inspect syntax manually and state that rendering was not verified.

## Example

This example shows a runtime flow from an application's entry point through
configuration loading, including the outcome when configuration is unavailable:

```mermaid
flowchart TD
    Start([Application starts]) --> LoadConfig[Load configuration]
    LoadConfig --> ConfigFound{Configuration found?}
    ConfigFound -->|Yes| CreateService[Create application service]
    ConfigFound -->|No| ReportError[Report configuration error]
    CreateService --> RunService[Run application service]
```
<!--
  C# XML Documentation Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261209
-->

# C# XML Documentation Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Add or update XML documentation comments only; preserve all other code, formatting, indentation and naming.

## Scope

Document types and members of all accessibility levels (public, internal, protected, private) unless repository policy or the user restricts
the scope, subject to the field and event-handler exclusions below. If the user requests "public API only", document
only public and protected types and members.

Document these member kinds when they are missing XML documentation:

- types
- constructors
- methods
- properties
- indexers
- events (declared with `event`), delegates, operators, and finalizers
- enum members, each with a single-line `<summary>`
- fields, when explicitly requested or when they are `public` or `protected` (never document `private` or `internal`
  fields unless asked). This field exclusion overrides the all-accessibility scope above.

## Existing documentation policy

Add missing comments by default. If the user requests updates, improve existing comments and add missing ones. When existing comments are inaccurate, incomplete or inconsistent and the requested scope is unclear, ask only if the decision materially affects the task: `Update` (improve), `Recreate` (replace) or `Ignore` (preserve). Otherwise preserve existing comments and continue with missing ones.

## Documentation Tags

### Top-level tag order

When a tag is used, apply this order:

1. `<summary>`
2. `<remarks>`
3. `<typeparam>`
4. `<param>`
5. `<returns>`
6. `<value>`
7. `<example>`
8. `<exception>`
9. `<seealso>`

### Inline tags

Use these inline tags where appropriate:

- `<c>` for inline code
- `<see cref="..."/>` for symbols in the current compilation
- `<see href="...">...</see>` for external links
- `<paramref name="..."/>` for parameter references
- `<typeparamref name="..."/>` for generic type parameter references

## Formatting Rules

All XML documentation must:

- Be well-formed XML.
- Escape special XML characters such as `<`, `>`, and `&` when needed.
- Keep each line at or below 120 characters where practical, but do not modify existing lines that exceed this limit.
- Use concise wording and avoid repeating the member name unnecessarily.

### Single-line tags

Prefer single-line form for these tags unless the content clearly requires multiple lines:

- `<summary>`
- `<typeparam>`
- `<param>`
- `<returns>`
- `<value>`

### Multi-line tags

Use multi-line blocks for these tags when present:

- `<remarks>`
- `<example>`
- `<exception>`

### Additional formatting guidance

- Place opening and closing tags on separate lines for multi-line blocks.
- Break lines at logical sentence boundaries.
- Prefer `<br/>` over `<para>` when a simple line break is needed.
- Indent `<code>` contents for readability, but do not otherwise change file formatting.

## Tag Rules

- Every documented type and member must have a `<summary>` tag or accurate `<inheritdoc/>`. Inherited tags satisfy parameter and return requirements when they resolve correctly.
- Every documented method and constructor parameter must have a matching `<param>` tag.
- Every documented generic type or method must document each type parameter with `<typeparam>`.
- Every documented non-`void` method must have a `<returns>` tag.
- Properties and indexers should include a `<value>` tag when it adds useful meaning.
- Use `<remarks>` only when extra context is useful.
- Use `<example>` only when the member would clearly benefit from a usage example.
- Use `<exception>` only for exceptions explicitly thrown by the member implementation.
- Use `<inheritdoc/>` on overrides or interface implementations when the inherited documentation is accurate; otherwise document the member fully.

## Event Handler Rule

Skip documentation for methods that are clearly event handlers or UI callbacks, including methods that:

- match common event-handler signatures such as `(object? sender, EventArgs e)`
- are wired directly to UI events
- are clearly intended only as framework callbacks

Do not skip a method solely because its name starts with `On`.

## Workflow

1. Scan eligible types and members using the scope and event-handler rules.
2. Apply the existing documentation policy and tag/formatting rules.

## Verification

Inspect the diff to ensure only authorized XML comments changed; verify well-formed XML, tag order and completeness. Use existing compiler/documentation checks when available. Resolve `cref` targets and parameter names against actual symbols. Document task results and cancellation only when supported by the contract. Do not imply undocumented dependency behavior is impossible.

## Example

This is an example of well-formed XML documentation comments for a method:

```xml
/// <summary>Saves the current document to the specified file path.</summary>
/// <remarks>
/// This method validates <paramref name="filePath"/> before attempting to save.<br/>
/// It does not create parent directories automatically.
/// </remarks>
/// <param name="filePath">The full path of the destination file.</param>
/// <returns><see langword="true"/> if the document is saved successfully; otherwise, <see langword="false"/>.</returns>
/// <example>
/// <code>
/// if (editor.Save(@"C:\Temp\note.txt"))
/// {
///     Console.WriteLine("Save completed.");
/// }
/// </code>
/// </example>
/// <exception cref="System.ArgumentException">
/// Thrown when <paramref name="filePath"/> is empty or consists only of whitespace.
/// </exception>
/// <seealso cref="System.IO.File"/>
public bool Save(string filePath)
{
    if (string.IsNullOrWhiteSpace(filePath))
    {
        throw new ArgumentException("A file path is required.", nameof(filePath));
    }

    return true;
}
```

<!-- 261205 -->

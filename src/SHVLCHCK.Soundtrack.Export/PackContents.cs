// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export;

/// <summary>
/// Which components of a game pack to write. A new value includes everything, and each property lists what is left out.
/// A component that is left out is still named in the manifest, as <see cref="PackManifest.NotIncluded"/>.
/// </summary>
public sealed record PackContents
{
    /// <summary>Every component: the same pack that earlier versions wrote.</summary>
    public static PackContents All { get; } = new();

    /// <summary>The names of the game states whose mix is left out.</summary>
    public IReadOnlySet<string> ExcludedStates { get; init; } = new HashSet<string>();

    /// <summary>The parts whose stem is left out.</summary>
    public IReadOnlySet<Role> ExcludedStems { get; init; } = new HashSet<Role>();

    /// <summary>The stingers whose files are left out, in every version.</summary>
    public IReadOnlySet<StingerKind> ExcludedStingers { get; init; } = new HashSet<StingerKind>();

    /// <summary>Whether the outro is written.</summary>
    public bool Outro { get; init; } = true;

    /// <summary>Whether the break is written.</summary>
    public bool Break { get; init; } = true;

    /// <summary>Whether the generated C# file that plays the pack (and only that: the README is always written) is written into a pack archive.</summary>
    public bool SetupFile { get; init; } = true;

    /// <summary>Whether the MIDI file is written.</summary>
    public bool Midi { get; init; } = true;

    /// <summary>Whether a state's mix is written.</summary>
    /// <param name="state">The state.</param>
    public bool Includes(GameState state) => !ExcludedStates.Contains(state.Name);

    /// <summary>Whether a part's stem is written.</summary>
    /// <param name="role">The part.</param>
    public bool Includes(Role role) => !ExcludedStems.Contains(role);

    /// <summary>Whether a stinger's files are written.</summary>
    /// <param name="kind">The stinger.</param>
    public bool Includes(StingerKind kind) => !ExcludedStingers.Contains(kind);

    /// <summary>True if nothing at all would be written beyond the manifest.</summary>
    /// <param name="states">The states of the pack.</param>
    public bool IsEmpty(IEnumerable<GameState> states) => !Outro && !Break && !Midi
        && !states.Any(Includes) && Enum.GetValues<Role>().All(r => !Includes(r))
        && Enum.GetValues<StingerKind>().All(k => !Includes(k));
}

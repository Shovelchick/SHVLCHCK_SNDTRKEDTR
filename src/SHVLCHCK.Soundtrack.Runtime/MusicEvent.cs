// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>What a <see cref="MusicEvent"/> reports.</summary>
public enum MusicEventKind
{
    /// <summary>A beat of the music went by.</summary>
    Beat,

    /// <summary>A section began. The name is the section.</summary>
    Section,

    /// <summary>A game state took effect. The name is the state.</summary>
    State,

    /// <summary>A stinger began. The name is the stinger.</summary>
    Stinger,

    /// <summary>The outro finished and the music stopped.</summary>
    Ended,
}

/// <summary>Something that happened in the music.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Name">The section, state or stinger, where there is one.</param>
/// <param name="Bar">Bar within the section, from 1.</param>
/// <param name="Beat">Beat within the bar, from 1.</param>
/// <param name="Version">For a stinger, which of its versions began, from 0.</param>
public readonly record struct MusicEvent(MusicEventKind Kind, string Name, int Bar, int Beat, int Version = 0);

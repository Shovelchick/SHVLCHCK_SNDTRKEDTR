// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// Everything that decides how a song sounds. A sampled style without a SoundFont falls back to the
/// style's synth voices.
/// </summary>
public sealed record Sound(Style Style, Mix Mix, SoundBank? Bank = null, float Cutoff = SongRenderer.OpenCutoff)
{
    /// <summary>Makes a sound from a style that ships with the engine.</summary>
    /// <param name="style">The style's name.</param>
    /// <param name="bank">A SoundFont, used if the style is sampled.</param>
    /// <returns>The sound, with the style's own mixer.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="style"/> is null.</exception>
    /// <exception cref="InvalidDataException">No style has that name.</exception>
    public static Sound Of(string style, SoundBank? bank = null)
    {
        ArgumentNullException.ThrowIfNull(style);
        var found = Catalog.FindStyle(style);
        return new Sound(found, found.Mix, bank);
    }

    /// <summary>The chiptune synth.</summary>
    public static Sound Default { get; } = Of("Chiptune");

    /// <summary>Whether the SoundFont is used: the style is sampled and a bank was supplied.</summary>
    public bool Sampled => Style.Sampled && Bank is not null;
}

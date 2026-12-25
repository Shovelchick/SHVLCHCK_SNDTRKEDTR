// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>
/// Everything that decides how a song sounds. A sampled style without a SoundFont falls back to the
/// style's synth voices.
/// </summary>
public sealed record Sound(Style Style, Mix Mix, SoundBank? Bank = null, float Cutoff = SongRenderer.OpenCutoff, InstrumentSettings? Instruments = null,
    IReadOnlyDictionary<StingerKind, StingerDefinition>? StingerDefinitions = null)
{
    /// <summary>Uses the instruments and mixer stored in a project.</summary>
    /// <param name="project">The project to play.</param>
    /// <param name="bank">The optional SoundFont.</param>
    /// <param name="cutoff">The arrangement's cutoff in hertz.</param>
    /// <returns>The project's sound.</returns>
    public static Sound From(Project project, SoundBank? bank = null, float cutoff = SongRenderer.OpenCutoff)
    {
        ArgumentNullException.ThrowIfNull(project);
        var i = project.EffectiveInstruments;
        return new Sound(new Style(project.Style, i.DrumKit, i.Bass, i.Harmony, i.Melody, i.Pad, i.CounterMelody, project.Mix, i.Sampled),
            project.Mix, bank, cutoff, i, project.EffectiveStingers);
    }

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

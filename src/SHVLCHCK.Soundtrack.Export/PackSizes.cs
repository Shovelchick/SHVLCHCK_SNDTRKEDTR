// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export;

/// <summary>
/// About how big each component of a game pack will be, in bytes, so a person can choose what to leave out.
/// Nothing is rendered to get these, so they take no time; they are close for WAV and rough for Ogg Vorbis.
/// </summary>
/// <param name="Loop">One game state mix or one stem: each holds the intro and two passes of the loop.</param>
/// <param name="Outro">The outro.</param>
/// <param name="Break">The break.</param>
/// <param name="Stingers">Every version of each stinger.</param>
public sealed record PackSizes(long Loop, long Outro, long Break, IReadOnlyDictionary<StingerKind, long> Stingers)
{
    private const double Tail = 1.5; // as in GamePack
    private const int BytesPerFrame = 4; // 16-bit stereo
    private const double OggShrink = 15; // an Ogg file is about a fifteenth of the WAV

    /// <summary>Estimates the components of a pack.</summary>
    /// <param name="song">The theme to export.</param>
    /// <param name="format">The audio format of every file.</param>
    /// <param name="bpm">The tempo, or null for the song's own.</param>
    /// <param name="sound">The instruments, or null for the synth.</param>
    /// <exception cref="ArgumentNullException"><paramref name="song"/> is null.</exception>
    public static PackSizes Estimate(Song song, AudioFormat format = AudioFormat.Wav, double? bpm = null, Sound? sound = null)
    {
        ArgumentNullException.ThrowIfNull(song);
        sound ??= Sound.Default;
        var tempo = bpm ?? song.Bpm;
        long Bytes(double frames) => (long)(frames * BytesPerFrame / (format == AudioFormat.Wav ? 1 : OggShrink));
        double OneShot(int ticks) => (ticks * 60.0 / (tempo * Music.TicksPerBeat) + Tail) * SongRenderer.SampleRate;

        var (intro, loop) = WavExporter.LoopFrames(song, tempo);
        var stingers = Enum.GetValues<StingerKind>().ToDictionary(k => k, k =>
            Enumerable.Range(0, Core.Stingers.VersionsOf(k, sound.StingerDefinitions)).Sum(version =>
                Bytes(OneShot(Core.Stingers.Write(k, song.Tonic, song.Mode, 0, sound.StingerDefinitions, version).LengthTicks))));
        return new PackSizes(Bytes(intro + 2.0 * loop), Bytes(OneShot(song.Outro.LengthTicks)),
            Bytes(OneShot(song.Break.LengthTicks)), stingers);
    }

    /// <summary>About how big a pack with these components would be, with its small files counted as nothing.</summary>
    /// <param name="contents">The components to write.</param>
    /// <param name="states">The states of the pack.</param>
    public long Total(PackContents contents, IEnumerable<GameState> states)
    {
        ArgumentNullException.ThrowIfNull(contents);
        ArgumentNullException.ThrowIfNull(states);
        var loops = states.Count(contents.Includes) + Enum.GetValues<Role>().Count(contents.Includes);
        return loops * Loop + (contents.Outro ? Outro : 0) + (contents.Break ? Break : 0)
            + Stingers.Where(s => contents.Includes(s.Key)).Sum(s => s.Value);
    }
}

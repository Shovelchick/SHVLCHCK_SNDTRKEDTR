// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export;

/// <summary>The files one export wrote.</summary>
public sealed record WavExport(string FullPath, string LoopPath);

/// <summary>Renders a song offline, with the same renderer that plays it live.</summary>
public static class WavExporter
{
    /// <summary>
    /// The intro followed by the loop twice, as interleaved stereo, and the intro's length in frames.
    /// The second pass carries the tail of the first, so its end runs straight back into its start.
    /// </summary>
    public static (float[] Samples, int IntroFrames) Render(Song song, GameState state,
        double? bpm = null, int octave = 0, Sound? sound = null)
    {
        ArgumentNullException.ThrowIfNull(song);
        ArgumentNullException.ThrowIfNull(state);
        var renderer = new SongRenderer(new CompiledSong(song), sound) { Octave = octave };
        if (bpm is { } tempo) renderer.Bpm = tempo;
        foreach (var role in Enum.GetValues<Role>())
            renderer.SetLayer(role, state.Plays(role, state.Intensity) ? 1 : 0, immediate: true);
        renderer.SetCutoff(state.Cutoff, immediate: true);

        var (intro, loop) = LoopFrames(song, renderer.Bpm);

        var samples = new float[(intro + 2 * loop) * 2];
        renderer.Render(samples);
        return (samples, intro);
    }

    /// <summary>The length of the intro and of one pass of the loop (A, B, A, C), in frames, without rendering anything.</summary>
    /// <param name="song">The song.</param>
    /// <param name="bpm">The tempo the renderer plays at.</param>
    internal static (int Intro, int Loop) LoopFrames(Song song, double bpm)
    {
        int Frames(int ticks) => (int)Math.Round(ticks * 60.0 / (bpm * Music.TicksPerBeat) * SongRenderer.SampleRate);
        return (Frames(song.Intro.LengthTicks), Frames(song.LoopLengthTicks));
    }

    /// <summary>
    /// Writes two files: <c>name</c> holds the intro and the loop, with loop points marked;
    /// <c>name-loop</c> holds only the loop, ready to repeat. Both are WAV unless <paramref name="format"/> says Ogg.
    /// <paramref name="progress"/> is told how far along the export is (0 to 1) and what it is doing.
    /// </summary>
    public static WavExport Export(Song song, GameState state, string directory, string name,
        double? bpm = null, int octave = 0, Sound? sound = null, AudioFormat format = AudioFormat.Wav,
        Action<double, string>? progress = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        progress?.Invoke(0, "Rendering the song");
        var (samples, intro) = Render(song, state, bpm, octave, sound);
        progress?.Invoke(0.6, "Writing the audio file");
        var loop = (samples.Length / 2 - intro) / 2;
        var second = samples.AsSpan((intro + loop) * 2, loop * 2);

        Directory.CreateDirectory(directory);
        var extension = AudioFile.Extension(format);
        var result = new WavExport(Path.Combine(directory, name + extension), Path.Combine(directory, name + "-loop" + extension));
        AudioFile.Write(result.FullPath, format, samples, SongRenderer.SampleRate, Ownership.Notice,
            (intro + loop, intro + 2 * loop));
        progress?.Invoke(0.85, "Writing the loop file");
        AudioFile.Write(result.LoopPath, format, second, SongRenderer.SampleRate, Ownership.Notice, (0, loop));
        return result;
    }
}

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
    /// Writes two files: <c>name.wav</c> holds the intro and the loop, with loop points marked;
    /// <c>name-loop.wav</c> holds only the loop, ready to repeat.
    /// </summary>
    public static WavExport Export(Song song, GameState state, string directory, string name,
        double? bpm = null, int octave = 0, Sound? sound = null)
    {
        var renderer = new SongRenderer(new CompiledSong(song), sound) { Octave = octave };
        if (bpm is { } tempo) renderer.Bpm = tempo;
        foreach (var role in Enum.GetValues<Role>())
            renderer.SetLayer(role, state.Plays(role, state.Intensity) ? 1 : 0, immediate: true);
        renderer.SetCutoff(state.Cutoff, immediate: true);

        int Frames(int ticks) =>
            (int)Math.Round(ticks * 60.0 / (renderer.Bpm * Music.TicksPerBeat) * SongRenderer.SampleRate);
        var intro = Frames(song.Intro.LengthTicks);
        var loop = Frames(song.A.LengthTicks + song.B.LengthTicks);

        // Render the loop twice and use the second pass: it already carries the tail of the first,
        // so its end runs straight back into its start.
        var samples = new float[(intro + 2 * loop) * 2];
        renderer.Render(samples);

        Directory.CreateDirectory(directory);
        var result = new WavExport(Path.Combine(directory, name + ".wav"), Path.Combine(directory, name + "-loop.wav"));
        var second = samples.AsSpan((intro + loop) * 2, loop * 2);
        WavFile.Write(result.FullPath, samples, SongRenderer.SampleRate, Ownership.Notice,
            (intro + loop, intro + 2 * loop));
        WavFile.Write(result.LoopPath, second, SongRenderer.SampleRate, Ownership.Notice, (0, loop));
        return result;
    }
}

// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text;
using NAudio.Wave;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export.Tests;

public sealed class WavExporterTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static short[] Samples(string path)
    {
        using var reader = new WaveFileReader(path);
        Assert.Equal((48_000, 2, 16),
            (reader.WaveFormat.SampleRate, reader.WaveFormat.Channels, reader.WaveFormat.BitsPerSample));
        var bytes = new byte[reader.Length];
        reader.ReadExactly(bytes);
        var samples = new short[bytes.Length / 2];
        Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
        return samples;
    }

    // The point of the loop file: repeating it must sound like the engine playing on.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(99)]
    public void LoopFileMatchesLaterPassesOfLivePlayback(int seed)
    {
        var song = Composer.Compose((ulong)seed);
        var export = WavExporter.Export(song, GameState.Combat, _folder, "theme", bpm: 120);
        const int Intro = 2 * 96_000, Loop = 16 * 96_000;

        var live = new SongRenderer(new CompiledSong(song)) { Bpm = 120 };
        var played = new float[(Intro + 4 * Loop) * 2];
        live.Render(played);

        var file = Samples(export.LoopPath);
        Assert.Equal(Loop * 2, file.Length);
        var fourthPass = played.AsSpan((Intro + 3 * Loop) * 2);
        for (var i = 0; i < file.Length; i++)
            Assert.InRange(file[i] - (short)(Math.Clamp(fourthPass[i], -1f, 1f) * short.MaxValue), -2, 2);
    }

    [Fact]
    public void FullFileCarriesLoopPointsAndTheOwnershipNotice()
    {
        var export = WavExporter.Export(Composer.Compose(1), GameState.Exploration, _folder, "theme", bpm: 120);
        const int Intro = 2 * 96_000, Loop = 16 * 96_000;

        Assert.Equal((Intro + 2 * Loop) * 2, Samples(export.FullPath).Length);

        var bytes = File.ReadAllBytes(export.FullPath);
        var text = Encoding.Latin1.GetString(bytes);
        Assert.Contains(Ownership.Notice, text);
        var smpl = text.LastIndexOf("smpl", StringComparison.Ordinal);
        Assert.Equal(Intro + Loop, BitConverter.ToInt32(bytes, smpl + 8 + 44));
        Assert.Equal(Intro + 2 * Loop - 1, BitConverter.ToInt32(bytes, smpl + 8 + 48));
        Assert.Equal(bytes.Length - 8, BitConverter.ToInt32(bytes, 4));
    }
}

// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio.Tests;

public class SongRendererTests
{
    private static SongRenderer Renderer(ulong seed = 3) => new(new CompiledSong(Composer.Compose(seed)));

    private static float[] Render(SongRenderer renderer, double seconds, int blockFrames = 512)
    {
        var all = new float[(int)(seconds * SongRenderer.SampleRate) * 2];
        for (var at = 0; at < all.Length; at += blockFrames * 2)
            renderer.Render(all.AsSpan(at, Math.Min(blockFrames * 2, all.Length - at)));
        return all;
    }

    [Fact]
    public void OutputIsAudibleAndWithinRange()
    {
        var samples = Render(Renderer(), 10);
        Assert.InRange(samples.Max(Math.Abs), 0.1f, 1f);
    }

    [Fact]
    public void OutputDoesNotDependOnBlockSize() =>
        Assert.Equal(Render(Renderer(), 8, 512), Render(Renderer(), 8, 441));

    [Fact]
    public void SectionsFollowEachOtherOnTheExactSample()
    {
        var renderer = Renderer();
        renderer.Bpm = 120; // one bar is 96000 frames
        var starts = new List<(SectionKind, long)>();
        long frame = 0;
        renderer.BeatStarted = (bar, beat) => { if (bar == 0 && beat == 0) starts.Add((renderer.Kind, frame)); };
        var one = new float[2];
        for (; frame < 96_000 * 26 + 1; frame++) renderer.Render(one);

        Assert.Equal(
            [(SectionKind.Intro, 0), (SectionKind.A, 192_000), (SectionKind.B, 960_000),
             (SectionKind.A, 1_728_000), (SectionKind.B, 2_496_000)],
            starts);
    }

    [Fact]
    public void TheOutroEndsTheMusic()
    {
        var renderer = Renderer();
        renderer.Jump(SectionKind.Outro);
        Render(renderer, 8);
        Assert.True(renderer.Finished);
        Assert.All(Render(renderer, 1), sample => Assert.InRange(sample, -0.001f, 0.001f));
    }

    [Fact]
    public void OctaveAndTempoChangesLeaveNoHangingNotes()
    {
        var renderer = Renderer();
        var random = new Random(1);
        var block = new float[1024];
        for (var i = 0; i < 6000; i++)
        {
            renderer.Octave = random.Next(-2, 3);
            renderer.Bpm = random.Next(60, 200);
            renderer.Render(block);
            Assert.InRange(renderer.HeldVoices, 0, 3); // bass, harmony and melody play one note each
        }
    }
}

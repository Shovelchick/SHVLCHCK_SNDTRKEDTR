using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio.Tests;

public class SongRendererTests
{
    private static SongRenderer Renderer(ulong seed = 3) => new(new CompiledSong(AdventureComposer.Compose(seed)));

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
    public void BarsStartOnTheExactSample()
    {
        var renderer = Renderer();
        renderer.Bpm = 120; // one bar is 96000 frames
        var starts = new List<long>();
        long frame = 0;
        renderer.BarStarted = () => starts.Add(frame);
        var one = new float[2];
        for (; frame < 96_000 * 12 + 1; frame++) renderer.Render(one);

        // Twelve bars: two of intro, eight of loop, two into the second pass.
        Assert.Equal(Enumerable.Range(0, 13).Select(i => i * 96_000L), starts);
        Assert.False(renderer.InIntro);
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

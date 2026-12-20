// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;

namespace SHVLCHCK.Soundtrack.MonoGame.Tests;

public class SoundtrackOutputTests
{
    [Fact]
    public void ASourceIsRequired() =>
        Assert.Throws<ArgumentNullException>(() => new SoundtrackOutput(null!));

    // A machine without a sound device cannot open any output, so those tests are skipped there.
    private static SoundtrackOutput? TryOpen(AudioSource source)
    {
        try
        {
            return new SoundtrackOutput(source);
        }
        catch (Exception e) when (e is not (ArgumentNullException or OutOfMemoryException))
        {
            Assert.Skip($"No audio output is available on this machine: {e.Message}");
            return null;
        }
    }

    [Fact]
    public void TheSourceIsAskedForStereoBlocksUntilTheOutputIsDisposed()
    {
        var calls = 0;
        var lengths = new HashSet<int>();
        var output = TryOpen(buffer =>
        {
            Interlocked.Increment(ref calls);
            lock (lengths) lengths.Add(buffer.Length);
            buffer.Clear();
        })!;
        using (output)
        {
            for (var i = 0; i < 100 && Volatile.Read(ref calls) == 0; i++)
            {
                output.Update(); // the fallback is fed from here
                Thread.Sleep(20);
            }
            Assert.True(Volatile.Read(ref calls) > 0);
        }
        var after = Volatile.Read(ref calls);
        Thread.Sleep(100);
        Assert.Equal(after, Volatile.Read(ref calls)); // nothing is pulled once it is disposed
        lock (lengths) Assert.All(lengths, length => Assert.Equal(0, length % 2));
    }

    [Fact]
    public void ASourceThatFailsEndsTheOutputWithoutEndingTheProcess()
    {
        var failures = new List<Exception>();
        var output = TryOpen(_ => throw new InvalidOperationException("boom"));
        using (output)
        {
            if (output!.FallbackReason is not null) Assert.Skip("The fallback output pulls from the game thread.");
            output.Failed += failures.Add;
            for (var i = 0; i < 100 && output.Error is null; i++) Thread.Sleep(20);
            Assert.IsType<InvalidOperationException>(output.Error);
        }
    }

    [Fact]
    public void DisposingTwiceIsHarmless()
    {
        var output = TryOpen(buffer => buffer.Clear())!;
        output.Dispose();
        output.Dispose();
    }

    [Fact]
    public void SamplesAreReadAtTheEnginesRate() =>
        Assert.Equal(48_000, SongRenderer.SampleRate);
}

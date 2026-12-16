// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime.Tests;

public class TransitionTests
{
    private const int Bar = 96_000, Beat = 24_000; // frames at 120 BPM

    private static (SoundtrackPlayer Player, List<MusicEvent> Events) Playing(ulong seed = 5)
    {
        // A negative latency makes events due at once, so the tests do not depend on the clock.
        var player = new SoundtrackPlayer { OutputLatency = TimeSpan.FromSeconds(-1) };
        var events = new List<MusicEvent>();
        player.Event += events.Add;
        player.Play(Composer.Compose(seed), bpm: 120);
        return (player, events);
    }

    private static float[] Render(SoundtrackPlayer player, int frames)
    {
        var all = new float[frames * 2];
        for (var at = 0; at < all.Length; at += 1024)
        {
            player.Render(all.AsSpan(at, Math.Min(1024, all.Length - at)));
            player.Update();
        }
        return all;
    }

    [Fact]
    public void EveryBeatIsReportedOnce()
    {
        var (player, events) = Playing();
        Render(player, Bar * 4);
        var beats = events.Where(e => e.Kind == MusicEventKind.Beat).ToList();
        Assert.Equal(16, beats.Count);
        Assert.Equal((1, 1), (beats[0].Bar, beats[0].Beat));
        Assert.Equal((2, 4), (beats[7].Bar, beats[7].Beat));
        Assert.Equal(["Intro", "A"], events.Where(e => e.Kind == MusicEventKind.Section).Select(e => e.Name));
    }

    [Fact]
    public void SectionJumpWaitsForThePhrase()
    {
        var (player, events) = Playing();
        Render(player, Bar * 3); // one bar into A
        player.GoTo(SectionKind.B);
        Render(player, Bar * 3 - 100);
        Assert.Equal((SectionKind.A, SectionKind.B), (player.Status.Section, player.Status.PendingSection));
        Render(player, 200);
        Assert.Equal(SectionKind.B, player.Status.Section);
        Assert.Null(player.Status.PendingSection);
        Assert.Equal((1, 1), (player.Status.Bar, player.Status.Beat));
        Assert.Equal("B", events.Last(e => e.Kind == MusicEventKind.Section).Name);
    }

    [Fact]
    public void EndPlaysTheOutroThenReportsItOnce()
    {
        var (player, events) = Playing();
        Render(player, Bar / 2);
        player.End();
        Render(player, Bar / 2 + 100);
        Assert.Equal(SectionKind.Outro, player.Status.Section);
        Render(player, Bar * 4);
        Assert.False(player.Status.Playing);
        Assert.Single(events, e => e.Kind == MusicEventKind.Ended);
    }

    [Fact]
    public void ANewSongCrossesOverFromTheNextBar()
    {
        var (player, _) = Playing();
        var (only, _) = Playing();
        var (next, _) = Playing(seed: 6);

        Render(player, Bar / 2);
        Render(only, Bar / 2);
        player.Play(Composer.Compose(6), fadeSeconds: 1, bpm: 120);

        // Untouched up to the bar line.
        Assert.Equal(Render(only, Bar / 2), Render(player, Bar / 2));
        // Both heard during the fade, then exactly the new song as if it had started on the bar.
        var fading = Render(player, 48_000);
        var fresh = Render(next, 48_000);
        Assert.NotEqual(fresh, fading);
        Assert.NotEqual(Render(only, 48_000), fading);
        Assert.Equal(Render(next, Bar), Render(player, Bar));
    }

    [Fact]
    public void AStingerStartsOnTheNextBeatAndEnds()
    {
        var (player, events) = Playing();
        var (plain, _) = Playing();
        Render(player, Beat / 2);
        Render(plain, Beat / 2);
        player.Stinger(StingerKind.Victory);

        Assert.Equal(Render(plain, Beat / 2), Render(player, Beat / 2));
        Assert.NotEqual(Render(plain, Bar), Render(player, Bar));
        Assert.Single(events, e => e is { Kind: MusicEventKind.Stinger, Name: "Victory" });

        // Once it and its ducking are over, the music is as it was.
        Render(plain, Bar);
        Render(player, Bar);
        Assert.Equal(Render(plain, Beat), Render(player, Beat));
    }

    [Fact]
    public void DuckingLowersTheMusicAndLetsItBack()
    {
        var (player, _) = Playing();
        var (plain, _) = Playing();
        Render(player, Bar);
        Render(plain, Bar);
        player.Duck(0.25f, seconds: 1);

        static double Loudness(float[] samples) => Math.Sqrt(samples.Average(s => (double)s * s));
        Render(player, 4800);
        Render(plain, 4800);
        Assert.InRange(Loudness(Render(player, 24_000)) / Loudness(Render(plain, 24_000)), 0.2, 0.3);

        Render(player, 48_000);
        Render(plain, 48_000);
        Assert.Equal(Render(plain, Beat), Render(player, Beat));
    }
}

// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime.Tests;

public class SoundtrackPlayerDetailTests
{
    private const int Bar = 96_000; // frames at 120 BPM

    private static SoundtrackPlayer Playing(GameState? state = null)
    {
        var player = new SoundtrackPlayer(state);
        player.Play(Composer.Compose(5), Quantize.Immediate);
        player.SetTempo(120);
        return player;
    }

    private static float[] Advance(SoundtrackPlayer player, int frames)
    {
        var all = new float[frames * 2];
        for (var at = 0; at < frames; at += 512)
            player.Render(all.AsSpan(at * 2, Math.Min(512, frames - at) * 2));
        return all;
    }

    private static double Peak(float[] samples) => samples.Max(Math.Abs);

    [Fact]
    public void ANewPlayerIsSilentAndNotPlaying()
    {
        var player = new SoundtrackPlayer();
        var status = player.Status;
        Assert.False(status.Playing);
        Assert.Equal(("exploration", null), (status.State, status.PendingState));
        Assert.Equal((1, 1, 0d), (status.Bar, status.Beat, status.Position));
        Assert.Equal(GameState.Exploration.Intensity, status.Intensity);
        Assert.Equal(Enum.GetValues<Role>().Length, status.LayerGains.Count);
        Assert.Equal(0, Peak(Advance(player, 1000)), 6);
    }

    [Fact]
    public void ThePlayerStartsInTheStateItWasGiven()
    {
        var player = new SoundtrackPlayer(GameState.Combat);
        Assert.Equal("combat", player.Status.State);
        Assert.Equal(1f, player.Status.Intensity);
    }

    [Fact]
    public void ArgumentsAreChecked()
    {
        var player = new SoundtrackPlayer();
        Assert.Throws<ArgumentNullException>(() => player.Play(null!));
        Assert.Throws<ArgumentNullException>(() => player.Revise(null!));
        Assert.Throws<ArgumentNullException>(() => player.SetState(null!));
        Assert.Throws<ArgumentNullException>(() => player.SetMix(null!));
    }

    [Fact]
    public void PlayingMakesSoundAndAdvancesThePosition()
    {
        var player = Playing();
        var samples = Advance(player, SongRenderer.SampleRate);
        Assert.True(Peak(samples) > 0.01);
        Assert.True(player.Status.Playing);
        Assert.True(player.Status.Position > 0);
        Assert.Equal(SectionKind.Intro, player.Status.Section);
    }

    [Fact]
    public void StopSilencesTheOutputAtOnce()
    {
        var player = Playing();
        Advance(player, 5000);
        player.Stop();
        Assert.Equal(0, Peak(Advance(player, 2000)), 6);
        Assert.False(player.Status.Playing);
    }

    [Fact]
    public void IntensityIsClampedToItsRange()
    {
        var player = Playing();
        player.SetIntensity(5);
        Advance(player, 100);
        Assert.Equal(1f, player.Status.Intensity);
        player.SetIntensity(-5);
        Advance(player, 100);
        Assert.Equal(0f, player.Status.Intensity);
    }

    [Fact]
    public void AnImmediateJumpMovesToTheNamedSection()
    {
        var player = Playing();
        Advance(player, 2000);
        player.GoTo(SectionKind.B, Quantize.Immediate);
        Advance(player, 100);
        Assert.Equal(SectionKind.B, player.Status.Section);
    }

    [Fact]
    public void AJumpOnAPhraseHasToWaitForOne()
    {
        var player = Playing();
        Advance(player, 2000);
        player.GoTo(SectionKind.B);
        Advance(player, 100);
        Assert.Equal(SectionKind.B, player.Status.PendingSection);
        Assert.Equal(SectionKind.Intro, player.Status.Section);
    }

    [Fact]
    public void AJumpWhileNothingPlaysIsIgnored()
    {
        var player = new SoundtrackPlayer();
        player.GoTo(SectionKind.B, Quantize.Immediate);
        Advance(player, 1000);
        Assert.Null(player.Status.PendingSection);
        Assert.False(player.Status.Playing);
    }

    [Fact]
    public void AnImmediateStateChangeAppliesAtOnceAndRaisesAnEvent()
    {
        var player = Playing();
        player.OutputLatency = TimeSpan.Zero;
        var events = new List<MusicEvent>();
        player.Event += events.Add;
        player.SetState(GameState.Combat, Quantize.Immediate);
        Advance(player, 100);
        Assert.Equal("combat", player.Status.State);
        Thread.Sleep(50);
        player.Update();
        Assert.Contains(events, e => e.Kind == MusicEventKind.State && e.Name == "combat");
    }

    [Fact]
    public void AStateChangeBeforeAnythingPlaysAppliesAtOnce()
    {
        var player = new SoundtrackPlayer();
        player.SetState(GameState.LowHealth);
        Advance(player, 100);
        Assert.Equal("low health", player.Status.State);
        Assert.Null(player.Status.PendingState);
        Assert.Equal(GameState.LowHealth.Intensity, player.Status.Intensity);
    }

    [Fact]
    public void ALowHealthStateFiltersTheMusicDarker()
    {
        double Brightness(GameState state)
        {
            var player = Playing(state);
            var samples = Advance(player, SongRenderer.SampleRate * 2);
            double total = 0;
            for (var i = 2; i < samples.Length; i++) total += Math.Pow(samples[i] - samples[i - 2], 2);
            return total;
        }
        var open = new GameState("open", GameState.LowHealth.Intensity, SongRenderer.OpenCutoff, [Role.Melody]);
        Assert.True(Brightness(GameState.LowHealth) < Brightness(open));
    }

    [Fact]
    public void AStingerRaisesItsEventAndAddsToTheOutput()
    {
        var player = Playing();
        player.OutputLatency = TimeSpan.Zero;
        var events = new List<MusicEvent>();
        player.Event += events.Add;
        player.Stinger(StingerKind.Victory, Quantize.Immediate);
        Advance(player, SongRenderer.SampleRate);
        Thread.Sleep(50);
        player.Update();
        Assert.Contains(events, e => e is { Kind: MusicEventKind.Stinger, Name: "Victory" });
    }

    [Fact]
    public void AStingerNeverPlaysTheSameVersionTwiceInARow()
    {
        var player = Playing();
        player.OutputLatency = TimeSpan.Zero;
        var events = new List<MusicEvent>();
        player.Event += events.Add;
        for (var i = 0; i < 40; i++)
        {
            player.Stinger(StingerKind.ItemGet, Quantize.Immediate);
            Advance(player, SongRenderer.SampleRate / 2);
        }
        Thread.Sleep(50);
        player.Update();
        var versions = events.Where(e => e.Kind == MusicEventKind.Stinger && e.Name == "ItemGet").Select(e => e.Version).ToArray();
        Assert.Equal(40, versions.Length);
        Assert.All(versions, v => Assert.InRange(v, 0, Stingers.Versions - 1));
        Assert.Equal(Stingers.Versions, versions.Distinct().Count());
        for (var i = 1; i < versions.Length; i++) Assert.NotEqual(versions[i - 1], versions[i]);
    }

    [Fact]
    public void AStingerPlaysTheVersionItIsAskedFor()
    {
        var player = Playing();
        player.OutputLatency = TimeSpan.Zero;
        var events = new List<MusicEvent>();
        player.Event += events.Add;
        foreach (var version in new[] { 2, 2, 1, 0 })
        {
            player.Stinger(StingerKind.Failure, Quantize.Immediate, version);
            Advance(player, SongRenderer.SampleRate / 2);
        }
        Thread.Sleep(50);
        player.Update();
        Assert.Equal([2, 2, 1, 0], events.Where(e => e.Kind == MusicEventKind.Stinger).Select(e => e.Version));
        Assert.Throws<ArgumentOutOfRangeException>(() => player.Stinger(StingerKind.Failure, version: Stingers.Versions));
    }

    [Fact]
    public void ThePickerNeverRepeatsAVersionButKeepsEachNameApart()
    {
        var picker = new StingerPicker(new Random(1));
        var last = new Dictionary<string, int>();
        for (var i = 0; i < 500; i++)
            foreach (var name in new[] { "Victory", "Danger" })
            {
                var version = picker.Next(name, 3);
                Assert.InRange(version, 0, 2);
                if (last.TryGetValue(name, out var before)) Assert.NotEqual(before, version);
                last[name] = version;
            }
        Assert.Equal(0, picker.Next("Only", 1));
        Assert.Equal(0, picker.Next("Only", 1));
        picker.Played("Victory", 1);
        for (var i = 0; i < 50; i++) { var v = picker.Next("Victory", 3); Assert.NotEqual(1, v); picker.Played("Victory", 1); }
        Assert.Throws<ArgumentOutOfRangeException>(() => picker.Next("Victory", 0));
    }

    [Fact]
    public void AStingerDoesNothingWhenNoSongHasBeenStarted()
    {
        var player = new SoundtrackPlayer();
        player.Stinger(StingerKind.Victory, Quantize.Immediate);
        Assert.Equal(0, Peak(Advance(player, 5000)), 6);
    }

    [Fact]
    public void TheMixAndTheOctaveAndTheTempoCanBeChangedWhilePlaying()
    {
        var player = Playing();
        var mix = Sound.Default.Mix;
        foreach (var role in Enum.GetValues<Role>()) mix = mix.With(role, mix[role] with { Mute = true });
        Advance(player, 1000);
        player.SetMix(mix);
        // Gains change over a few milliseconds, then everything is silent.
        Advance(player, SongRenderer.SampleRate / 2);
        Assert.Equal(0, Peak(Advance(player, 4000)), 3);

        player.SetOctave(9); // clamped to two octaves
        player.SetTempo(1000); // clamped to 240
        Advance(player, 1000);
        Assert.True(player.Status.Playing);
    }

    [Fact]
    public void ARevisionKeepsPlayingWithoutAGap()
    {
        var player = Playing();
        Advance(player, 5000);
        var tick = player.Status.Position;
        player.Revise(Composer.Compose(5) with { Seed = 77 }, Quantize.Immediate);
        Advance(player, 1000);
        Assert.True(player.Status.Position > tick);
        Assert.True(player.Status.Playing);
    }

    [Fact]
    public void RecentOutputIsKeptForDisplayAndOlderOutputIsZeroPadded()
    {
        var player = Playing();
        var played = Advance(player, 4000);
        var recent = new float[10_000];
        player.CopyRecent(recent);
        // The latest 4000 frames sit at the end, the earlier part is the padding.
        var mono = new float[4000];
        for (var i = 0; i < mono.Length; i++) mono[i] = (played[2 * i] + played[2 * i + 1]) * 0.5f;
        Assert.Equal(mono, recent[^4000..]);
        Assert.All(recent[..(10_000 - 8192)], s => Assert.Equal(0f, s));
    }

    [Fact]
    public void AShortDisplayBufferGetsTheLatestFrames()
    {
        var player = Playing();
        var played = Advance(player, 3000);
        var recent = new float[100];
        player.CopyRecent(recent);
        Assert.Equal((played[2 * 2999] + played[2 * 2999 + 1]) * 0.5f, recent[^1]);
    }

    [Fact]
    public void AnEmptyDisplayBufferIsAccepted()
    {
        var player = Playing();
        Advance(player, 100);
        player.CopyRecent([]);
    }

    [Fact]
    public void TheEndedEventIsRaisedOnceWhenTheOutroFinishes()
    {
        var player = Playing();
        player.OutputLatency = TimeSpan.Zero;
        player.SetTempo(240);
        var events = new List<MusicEvent>();
        player.Event += events.Add;
        player.End(Quantize.Immediate);
        Advance(player, SongRenderer.SampleRate * 8);
        Thread.Sleep(50);
        player.Update();
        Assert.Equal(1, events.Count(e => e.Kind == MusicEventKind.Ended));
        Assert.False(player.Status.Playing);
    }

    [Fact]
    public void BeatsAreNumberedFromOneInTheEvents()
    {
        var player = Playing();
        player.OutputLatency = TimeSpan.Zero;
        var events = new List<MusicEvent>();
        player.Event += events.Add;
        Advance(player, Bar + 1000);
        Thread.Sleep(50);
        player.Update();
        var beats = events.Where(e => e.Kind == MusicEventKind.Beat).ToList();
        Assert.Equal((1, 1), (beats[0].Bar, beats[0].Beat));
        Assert.Contains(beats, e => e.Bar == 1 && e.Beat == 4);
        Assert.Contains(beats, e => e.Bar == 2 && e.Beat == 1);
    }

    [Fact]
    public void ADuckingLevelIsClampedAndTheLevelReturns()
    {
        var player = Playing();
        Advance(player, 1000);
        var normal = Peak(Advance(player, 4000));
        player.Duck(-4, 0.2); // clamped to a level of zero
        var quiet = Peak(Advance(player, 3000));
        Assert.True(quiet < normal);
        Advance(player, SongRenderer.SampleRate * 2);
        Assert.True(Peak(Advance(player, 8000)) > quiet);
    }

    [Fact]
    public void AQuantizeEnumHasTheFourGrains() =>
        Assert.Equal([Quantize.Immediate, Quantize.Beat, Quantize.Bar, Quantize.Phrase], Enum.GetValues<Quantize>());

    [Fact]
    public void ThePlayerStatusRecordCompares()
    {
        var player = new SoundtrackPlayer();
        Assert.Equal(player.Status.State, player.Status.State);
        Assert.Equal(TimeSpan.FromMilliseconds(100), player.OutputLatency);
    }
}

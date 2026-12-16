// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime.Tests;

public class SoundtrackPlayerTests
{
    private const int Bar = 96_000; // frames at 120 BPM

    private static SoundtrackPlayer Playing()
    {
        var player = new SoundtrackPlayer();
        player.Play(Composer.Compose(5));
        player.SetTempo(120);
        return player;
    }

    private static void Advance(SoundtrackPlayer player, int frames)
    {
        var block = new float[1024];
        while (frames > 0)
        {
            var count = Math.Min(frames, 512);
            player.Render(block.AsSpan(0, count * 2));
            frames -= count;
        }
    }

    private static float Gain(SoundtrackPlayer player, Role role) => player.Status.LayerGains[(int)role];

    [Fact]
    public void ExplorationPlaysWithoutDrums()
    {
        var player = Playing();
        Advance(player, 100);
        Assert.Equal((1f, 1f, 1f), (Gain(player, Role.Harmony), Gain(player, Role.Bass), Gain(player, Role.Melody)));
        Assert.Equal((0f, 0f), (Gain(player, Role.Drums), Gain(player, Role.Percussion)));
    }

    [Fact]
    public void StateChangeWaitsForTheBarThenFades()
    {
        var player = Playing();
        Advance(player, Bar / 2);
        player.SetState(GameState.Combat);
        Advance(player, Bar / 2 - 10);
        Assert.Equal("exploration", player.Status.State);
        Assert.Equal("combat", player.Status.PendingState);
        Assert.Equal(0f, Gain(player, Role.Drums));

        Advance(player, 1000);
        Assert.Equal("combat", player.Status.State);
        Assert.Null(player.Status.PendingState);
        Assert.InRange(Gain(player, Role.Drums), 0.01f, 0.2f); // fading, not switched

        Advance(player, SongRenderer.SampleRate / 2);
        Assert.Equal(1f, Gain(player, Role.Drums));
        Assert.Equal(1f, Gain(player, Role.Percussion));
    }

    [Fact]
    public void LowHealthSilencesTheMelody()
    {
        var player = Playing();
        player.SetState(GameState.LowHealth, Quantize.Immediate);
        Advance(player, SongRenderer.SampleRate);
        Assert.Equal(0f, Gain(player, Role.Melody));
        Assert.Equal(1f, Gain(player, Role.Drums));
    }

    [Fact]
    public void IntensityAddsLayersAndDoesNotFlicker()
    {
        var player = Playing();
        void Set(float value) { player.SetIntensity(value); Advance(player, SongRenderer.SampleRate / 2); }

        Set(0.52f);
        Assert.Equal(1f, Gain(player, Role.Drums));
        Set(0.47f); // just under the threshold, so it stays
        Assert.Equal(1f, Gain(player, Role.Drums));
        Set(0.4f);
        Assert.Equal(0f, Gain(player, Role.Drums));
        Set(0.47f); // and does not come back until the threshold
        Assert.Equal(0f, Gain(player, Role.Drums));
    }

    [Fact]
    public void StopIsSilent()
    {
        var player = Playing();
        Advance(player, Bar);
        player.Stop();
        var block = new float[1024];
        Array.Fill(block, 1f);
        player.Render(block);
        Assert.All(block, sample => Assert.Equal(0f, sample));
        Assert.False(player.Status.Playing);
    }
}

// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime.Tests;

public class ReviseTests
{
    private static float[] Render(SoundtrackPlayer player, int frames)
    {
        var all = new float[frames * 2];
        player.Render(all);
        return all;
    }

    [Fact]
    public void ARevisionComesInOnTheNextBarWithoutLosingThePlace()
    {
        const int Bar = 96_000; // frames at 120 BPM
        var song = Composer.Compose(5);
        var changed = Arranger.Arrange(song, remix: Remix.Complex).Song;
        var player = new SoundtrackPlayer();
        var plain = new SoundtrackPlayer();
        player.Play(song, bpm: 120);
        plain.Play(song, bpm: 120);

        Render(player, Bar * 3 + 500);
        Render(plain, Bar * 3 + 500);
        player.Revise(changed);
        Assert.Equal(Render(plain, Bar - 500), Render(player, Bar - 500));
        Assert.NotEqual(Render(plain, Bar), Render(player, Bar));
        // Five bars in, two of them intro: A is at the start of its fourth bar.
        Assert.Equal((SectionKind.A, 4), (player.Status.Section, player.Status.Bar));
    }
}

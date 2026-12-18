// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime.Tests;

public class ScopeTests
{
    [Fact]
    public void TheLatestSoundCanBeReadBackForDrawing()
    {
        var player = new SoundtrackPlayer();
        var silent = new float[2048];
        player.CopyRecent(silent);
        Assert.All(silent, s => Assert.Equal(0f, s));

        player.Play(Composer.Compose(5));
        var block = new float[1024];
        for (var i = 0; i < 200; i++) player.Render(block);
        var recent = new float[2048];
        player.CopyRecent(recent);
        Assert.Contains(recent, s => Math.Abs(s) > 0.01f);

        // Asking for more than is kept gives silence first, then what there is.
        var large = new float[20_000];
        player.CopyRecent(large);
        Assert.All(large.Take(10_000), s => Assert.Equal(0f, s));
    }
}

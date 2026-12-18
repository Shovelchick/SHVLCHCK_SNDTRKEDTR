// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Export.Tests;

public sealed class EqualizerTests
{
    private static float[] Render(Mix mix)
    {
        var sound = Sound.Default with { Mix = mix };
        var renderer = new SongRenderer(new CompiledSong(Composer.Compose(3)), sound);
        var samples = new float[SongRenderer.SampleRate * 2 * 10];
        renderer.Render(samples);
        return samples;
    }

    // How much of the sound is high pitched: the size of the change from one sample to the next.
    private static double Brightness(float[] samples)
    {
        double total = 0;
        for (var i = 2; i < samples.Length; i++) total += Math.Pow(samples[i] - samples[i - 2], 2);
        return Math.Sqrt(total / samples.Length);
    }

    private static double Loudness(float[] samples) => Math.Sqrt(samples.Sum(s => (double)s * s) / samples.Length);

    private static Mix Flat => Sound.Default.Mix;

    [Fact]
    public void AFlatEqualizerLeavesTheSoundAsItWas()
    {
        Assert.Equal(Render(Flat), Render(Flat with { Master = default }));
        Assert.True(default(Tone).IsFlat);
    }

    [Fact]
    public void TheResponseIsWhatTheBandsSay()
    {
        var tone = new Tone(Mid: 6);
        Assert.InRange(Equalizer.ResponseDb(tone, 1000), 5.8f, 6.2f);
        Assert.InRange(Math.Abs(Equalizer.ResponseDb(tone, 60)), 0f, 1f);
        Assert.InRange(Math.Abs(Equalizer.ResponseDb(tone, 16_000)), 0f, 1f);
        Assert.Equal(0f, Equalizer.ResponseDb(default, 1000), 3);
        Assert.Equal(-9f, Equalizer.ResponseDb(new Tone(High: -9), 10_000), 0.05f);
        Assert.Equal(9f, Equalizer.ResponseDb(new Tone(Low: 9), 80), 0.05f);
    }

    [Fact]
    public void TheCurvePassesThroughEveryValueAndStaysSmoothBetween()
    {
        foreach (var gain in new[] { 9f, -9f })
        {
            var tone = new Tone(gain, gain, gain, gain, gain);
            for (var band = 0; band < Tone.Bands; band++)
                Assert.Equal(gain, Equalizer.ResponseDb(tone, Equalizer.Frequencies[band]), 0.05f);
            for (var hertz = 80; hertz <= 10_000; hertz += 40)
                Assert.InRange(Math.Abs(Equalizer.ResponseDb(tone, hertz) - gain), 0f, 2f);
        }

        foreach (var tone in new[] { new Tone(12, -12, 12, -12, 12), new Tone(-12, -6, 0, 6, 12), new Tone(0, 0, 12, 0, 0) })
            for (var band = 0; band < Tone.Bands; band++)
                Assert.Equal(tone[band], Equalizer.ResponseDb(tone, Equalizer.Frequencies[band]), 0.05f);
    }

    [Fact]
    public void TheMasterEqualizerChangesTheWholeMix()
    {
        var normal = Render(Flat);
        var dark = Render(Flat with { Master = new Tone(HighMid: -12, High: -12) });
        var bright = Render(Flat with { Master = new Tone(HighMid: 12, High: 12) });
        Assert.True(Brightness(dark) < Brightness(normal));
        Assert.True(Brightness(bright) > Brightness(normal));
    }

    [Fact]
    public void APartsEqualizerChangesJustThatPart()
    {
        var mix = Flat;
        var boosted = mix.With(Role.Bass, mix[Role.Bass] with { Eq = new Tone(Low: 12, LowMid: 6) });
        var normal = Render(mix);
        var changed = Render(boosted);
        Assert.NotEqual(normal, changed);
        Assert.True(Loudness(changed) > Loudness(normal));
    }

    [Fact]
    public void ToneSettingsStayWithinTheirRange()
    {
        Assert.Equal(Tone.MaxGain, default(Tone).With(2, 40).Mid);
        Assert.Equal(-Tone.MaxGain, default(Tone).With(0, -40).Low);
        Assert.Throws<ArgumentOutOfRangeException>(() => default(Tone).With(5, 1));
    }
}

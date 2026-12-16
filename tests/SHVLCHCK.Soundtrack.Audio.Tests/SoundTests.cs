// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio.Tests;

public sealed class SoundTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static float[] Render(Sound sound, double seconds = 5, string genre = "Adventure", int block = 512)
    {
        var renderer = new SongRenderer(new CompiledSong(Composer.Compose(3, genre)), sound);
        var samples = new float[(int)(seconds * SongRenderer.SampleRate) * 2];
        for (var at = 0; at < samples.Length; at += block * 2)
            renderer.Render(samples.AsSpan(at, Math.Min(block * 2, samples.Length - at)));
        return samples;
    }

    private static double Loudness(IEnumerable<float> samples) => Math.Sqrt(samples.Average(s => (double)s * s));

    private static Sound With(Sound sound, Func<Channel, Channel> change)
    {
        var mix = sound.Mix;
        foreach (var role in Enum.GetValues<Role>()) mix = mix.With(role, change(mix[role]));
        return sound with { Mix = mix };
    }

    [Fact]
    public void EveryGenreAndStyleIsAudibleAndInRange()
    {
        foreach (var genre in Catalog.Genres)
            foreach (var style in Catalog.Styles)
            {
                var samples = Render(Sound.Of(style.Name), genre: genre.Name);
                Assert.True(Loudness(samples) > 0.01, $"{genre.Name} {style.Name} is silent");
                Assert.All(samples, s => Assert.InRange(s, -1f, 1f));
            }
    }

    [Fact]
    public void EffectsDoNotDependOnBlockSize()
    {
        var sound = Sound.Of("Electronic");
        var a = Render(sound, block: 512);
        var b = Render(sound, block: 137);
        for (var i = 0; i < a.Length; i++) Assert.Equal(a[i], b[i], 0.002f);
    }

    [Fact]
    public void MuteAndSoloChooseWhatIsHeard()
    {
        var silent = Render(With(Sound.Default, c => c with { Mute = true }));
        Assert.All(silent, s => Assert.InRange(s, -1e-4f, 1e-4f));

        var sound = Sound.Default;
        var soloed = sound with { Mix = sound.Mix.With(Role.Bass, sound.Mix.Bass with { Solo = true }) };
        Assert.Equal(0, soloed.Mix.Level(Role.Melody));
        Assert.InRange(Loudness(Render(soloed)), 0.01, Loudness(Render(sound)));
    }

    [Fact]
    public void PanMovesTheSound()
    {
        var samples = Render(With(Sound.Default, c => c with { Pan = -1 }));
        Assert.True(Loudness(samples.Where((_, i) => i % 2 == 0)) > 0.01);
        Assert.InRange(Loudness(samples.Where((_, i) => i % 2 == 1)), 0, 1e-4);
    }

    [Theory]
    [InlineData(1f, 0f)]
    [InlineData(0f, 1f)]
    public void ReverbAndEchoAddToTheSound(float reverb, float echo)
    {
        var dry = Render(Sound.Default);
        var wet = Render(With(Sound.Default, c => c with { Reverb = reverb, Echo = echo }));
        Assert.True(Loudness(dry.Zip(wet, (x, y) => x - y)) > 0.005);
    }

    [Fact]
    public void ASoundFontPlaysAndObeysTheMixer()
    {
        var bank = SoundBank.Load(TinySoundFont.Write(_folder));
        var sound = Sound.Of("Realistic", bank);
        Assert.True(sound.Sampled);

        var samples = Render(sound);
        Assert.True(Loudness(samples) > 0.01);
        Assert.NotEqual(Render(Sound.Of("Realistic")), samples);
        Assert.InRange(Loudness(Render(With(sound, c => c with { Mute = true }))), 0, 1e-4);
    }

    [Fact]
    public void ADamagedSoundFontIsReportedAsInvalidData()
    {
        var path = Path.Combine(_folder, "bad.sf2");
        File.WriteAllText(path, "not a SoundFont");
        Assert.Throws<InvalidDataException>(() => SoundBank.Load(path));
    }
}

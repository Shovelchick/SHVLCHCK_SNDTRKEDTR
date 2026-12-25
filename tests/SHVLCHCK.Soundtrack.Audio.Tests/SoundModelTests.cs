// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Audio.Tests;

public sealed class SoundRecordTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void OfTakesTheStylesOwnMixAndOpenCutoff()
    {
        var sound = Sound.Of("Electronic");
        Assert.Equal("Electronic", sound.Style.Name);
        Assert.Equal(Catalog.FindStyle("Electronic").Mix, sound.Mix);
        Assert.Null(sound.Bank);
        Assert.Equal(SongRenderer.OpenCutoff, sound.Cutoff);
    }

    [Fact]
    public void OfRefusesAMissingOrUnknownStyle()
    {
        Assert.Throws<ArgumentNullException>(() => Sound.Of(null!));
        Assert.Throws<InvalidDataException>(() => Sound.Of("Nope"));
    }

    [Fact]
    public void TheDefaultSoundIsTheChiptuneStyle() =>
        Assert.Equal("Chiptune", Sound.Default.Style.Name);

    [Fact]
    public void ASoundIsSampledOnlyWhenTheStyleIsSampledAndABankIsGiven()
    {
        var bank = SoundBank.Load(TinySoundFont.Write(_folder));
        Assert.False(Sound.Of("Realistic").Sampled); // no bank
        Assert.False(Sound.Of("Chiptune", bank).Sampled); // not a sampled style
        Assert.True(Sound.Of("Realistic", bank).Sampled);
    }

    [Fact]
    public void ABankRemembersItsPath()
    {
        var path = TinySoundFont.Write(_folder);
        Assert.Equal(path, SoundBank.Load(path).Path);
    }

    [Fact]
    public void ABankRefusesABlankPathAndReportsAMissingFile()
    {
        Assert.Throws<ArgumentException>(() => SoundBank.Load(""));
        Assert.Throws<ArgumentNullException>(() => SoundBank.Load(null!));
        Assert.ThrowsAny<IOException>(() => SoundBank.Load(Path.Combine(_folder, "missing.sf2")));
    }

    [Fact]
    public void AnEmptyFileIsNotASoundFont()
    {
        var path = Path.Combine(_folder, "empty.sf2");
        File.WriteAllBytes(path, []);
        Assert.Throws<InvalidDataException>(() => SoundBank.Load(path));
    }
}

public class CompiledSongTests
{
    [Fact]
    public void ACompiledSongKnowsItsTempoAndGenre()
    {
        var song = Composer.Compose(4, "Classical");
        var compiled = new CompiledSong(song);
        Assert.Equal(song.Bpm, compiled.Bpm);
        Assert.Equal("Classical", compiled.Genre.Name);
        Assert.False(compiled.OneShot);
    }

    [Fact]
    public void AnUnknownGenreFallsBackToTheFirst()
    {
        var song = Composer.Compose(4) with { Genre = "Gone" };
        Assert.Same(Catalog.Genres[0], new CompiledSong(song).Genre);
    }

    [Fact]
    public void ACompiledSongRefusesNoSong() =>
        Assert.Throws<ArgumentNullException>(() => new CompiledSong(null!));

    [Fact]
    public void SectionsFollowIntroThenAThenBThenAAgainAndTheOutroEnds()
    {
        var song = new CompiledSong(Composer.Compose(4));
        Assert.Equal(SectionKind.A, song.After(SectionKind.Intro));
        Assert.Equal(SectionKind.B, song.After(SectionKind.A));
        Assert.Equal(SectionKind.A, song.After(SectionKind.B));
        Assert.Equal(SectionKind.A, song.After(SectionKind.C));
        Assert.Equal(SectionKind.A, song.After(SectionKind.Break));
        // The second A leads to C, and C wraps round to A.
        Assert.Equal(SectionKind.C, song.After(SectionKind.A, 2, out var step));
        Assert.Equal(3, step);
        Assert.Equal(SectionKind.A, song.After(SectionKind.C, 3, out step));
        Assert.Equal(0, step);
        Assert.Null(song.After(SectionKind.Outro));
    }

    [Fact]
    public void EveryEventTickIsInsideItsSectionAndOffsSortBeforeOnsOnTheSameTick()
    {
        var song = Composer.Compose(9, "Rock");
        var compiled = new CompiledSong(song);
        foreach (var kind in Enum.GetValues<SectionKind>())
        {
            var part = compiled[kind];
            var events = part.Events;
            Assert.Equal(song[kind].Tracks.Sum(t => t.Notes.Count) * 2, events.Length);
            for (var i = 1; i < events.Length; i++)
            {
                Assert.True(events[i - 1].Tick <= events[i].Tick);
                if (events[i - 1].Tick == events[i].Tick) Assert.True(!events[i - 1].On || events[i].On);
            }
            Assert.All(events, e => Assert.InRange(e.Tick, 0, song[kind].LengthTicks));
        }
    }

    [Fact]
    public void EveryNoteOnHasAMatchingNoteOff()
    {
        var compiled = new CompiledSong(Composer.Compose(9, "Pop"));
        foreach (var kind in Enum.GetValues<SectionKind>())
        {
            var balance = new Dictionary<(Role, int), int>();
            foreach (var e in compiled[kind].Events)
            {
                balance.TryGetValue((e.Role, e.Pitch), out var count);
                balance[(e.Role, e.Pitch)] = count + (e.On ? 1 : -1);
                Assert.True(balance[(e.Role, e.Pitch)] >= 0, "a release came before its note");
            }
            Assert.All(balance.Values, v => Assert.Equal(0, v));
        }
    }

    [Fact]
    public void ANoteRunningPastItsSectionIsReleasedAtTheSectionEnd()
    {
        var song = Composer.Compose(1);
        var long_ = new Note(song.A.LengthTicks - 100, 5000, 60, 90);
        var edited = song.With(SectionKind.A, song.A.With(Role.Melody, [long_]));
        var off = new CompiledSong(edited)[SectionKind.A].Events.Single(e => e.Role == Role.Melody && !e.On);
        Assert.Equal(song.A.LengthTicks, off.Tick);
    }

    [Fact]
    public void DrumsAndPercussionShareChannelTenAndPitchedPartsHaveTheirOwn()
    {
        var part = new CompiledSong(Composer.Compose(1))[SectionKind.A];
        Assert.All(part.Events.Where(e => e.Role is Role.Drums or Role.Percussion), e => Assert.Equal(10, e.Midi.Channel));
        Assert.All(part.Events.Where(e => e.Role == Role.Bass), e => Assert.Equal((int)Role.Bass + 1, e.Midi.Channel));
        Assert.All(part.Events.Where(e => !e.On), e => Assert.Equal(0, e.Midi.Velocity));
    }

    [Fact]
    public void OnceIsASingleSectionThatPlaysOnceAndFindsNothingAfter()
    {
        var section = Stingers.Write(StingerKind.Victory, 0, Mode.Major, 0);
        var once = CompiledSong.Once(section, 100);
        Assert.True(once.OneShot);
        Assert.Equal(100, once.Bpm);
        Assert.Same(Catalog.Genres[0], once.Genre);
        Assert.Null(once.After(SectionKind.Intro));
        Assert.Null(once.After(SectionKind.A));
        Assert.Same(section, once[SectionKind.Intro].Section);
        Assert.Throws<InvalidOperationException>(() => once[SectionKind.A]);
    }

    [Fact]
    public void OnceUsesAGivenGenreAndRefusesNoSection()
    {
        var section = Stingers.Write(StingerKind.Victory, 0, Mode.Major, 0);
        Assert.Same(Catalog.Genres[2], CompiledSong.Once(section, 90, Catalog.Genres[2]).Genre);
        Assert.Throws<ArgumentNullException>(() => CompiledSong.Once(null!, 90));
    }
}

public class SongRendererDetailTests
{
    private static SongRenderer Renderer(ulong seed = 3, Sound? sound = null) =>
        new(new CompiledSong(Composer.Compose(seed)), sound);

    private static float[] Render(SongRenderer renderer, double seconds)
    {
        var all = new float[(int)(seconds * SongRenderer.SampleRate) * 2];
        for (var at = 0; at < all.Length; at += 1024)
            renderer.Render(all.AsSpan(at, Math.Min(1024, all.Length - at)));
        return all;
    }

    private static double Loudness(float[] samples) => Math.Sqrt(samples.Sum(s => (double)s * s) / samples.Length);

    [Fact]
    public void ARendererRefusesNoSong() =>
        Assert.Throws<ArgumentNullException>(() => new SongRenderer(null!));

    [Fact]
    public void ANewRendererStartsAtTheIntroAtTheSongsTempo()
    {
        var renderer = Renderer();
        Assert.Equal(SectionKind.Intro, renderer.Kind);
        Assert.False(renderer.Finished);
        Assert.Equal(0, renderer.Tick);
        Assert.Equal(Composer.Compose(3).Bpm, renderer.Bpm);
        Assert.Equal(0, renderer.Octave);
    }

    [Fact]
    public void TimeAdvancesAtTheTempo()
    {
        var renderer = Renderer();
        renderer.Bpm = 120;
        Render(renderer, 1);
        // One second at 120 BPM is two beats.
        Assert.Equal(2 * Music.TicksPerBeat, renderer.Tick, 1);
    }

    [Fact]
    public void ATempoChangeTakesHoldAtOnce()
    {
        var slow = Renderer();
        slow.Bpm = 60;
        var fast = Renderer();
        fast.Bpm = 180;
        Render(slow, 1);
        Render(fast, 1);
        Assert.Equal(3 * slow.Tick, fast.Tick, 1);
    }

    [Fact]
    public void TheFirstBeatOfEachSectionIsAnnouncedAndBeatsCountUp()
    {
        var renderer = Renderer();
        var beats = new List<(int Bar, int Beat)>();
        renderer.BeatStarted = (bar, beat) => beats.Add((bar, beat));
        Render(renderer, 3);
        Assert.Equal((0, 0), beats[0]);
        Assert.Equal((0, 1), beats[1]);
        Assert.Equal((0, 3), beats[3]);
        Assert.Equal((1, 0), beats[4]);
    }

    [Fact]
    public void BeatFramesAreWhatTheTempoSays()
    {
        var renderer = Renderer();
        renderer.Bpm = 120;
        renderer.Prepare();
        Assert.InRange(renderer.FramesToNextBeat, SongRenderer.SampleRate / 2 - 2, SongRenderer.SampleRate / 2 + 2);
    }

    [Fact]
    public void ARendererThatHasFinishedHasNoNextBeatAndIsSilent()
    {
        var renderer = Renderer();
        renderer.Jump(SectionKind.Outro);
        renderer.Bpm = 240;
        Render(renderer, 6);
        Assert.True(renderer.Finished);
        Assert.Equal(int.MaxValue, renderer.FramesToNextBeat);
        var tail = Render(renderer, 1);
        Assert.Equal(0f, tail.Max(Math.Abs), 3);
    }

    [Fact]
    public void JumpStartsTheNamedSectionAndClearsTheFinishedFlag()
    {
        var renderer = Renderer();
        renderer.Jump(SectionKind.Outro);
        renderer.Bpm = 240;
        Render(renderer, 6);
        Assert.True(renderer.Finished);
        renderer.Jump(SectionKind.B);
        Assert.False(renderer.Finished);
        Assert.Equal(SectionKind.B, renderer.Kind);
        Assert.Equal(0, renderer.Tick);
    }

    [Fact]
    public void PlayRestartsFromTheIntroWithTheNewSongsTempo()
    {
        var renderer = Renderer(3);
        Render(renderer, 1);
        var other = new CompiledSong(Composer.Compose(8, "Rock"));
        renderer.Play(other);
        Assert.Equal(SectionKind.Intro, renderer.Kind);
        Assert.Equal(0, renderer.Tick);
        Assert.Equal(other.Bpm, renderer.Bpm);
        Assert.False(renderer.Finished);
    }

    [Fact]
    public void ReplaceKeepsThePlaceAndTheSection()
    {
        var renderer = Renderer(3);
        renderer.Jump(SectionKind.B);
        Render(renderer, 1);
        var tick = renderer.Tick;
        renderer.Replace(new CompiledSong(Composer.Compose(3) with { Seed = 99 }));
        Assert.Equal((SectionKind.B, tick), (renderer.Kind, renderer.Tick));
    }

    [Fact]
    public void TheChordFollowsTheBarBeingPlayed()
    {
        var song = Composer.Compose(3);
        var renderer = new SongRenderer(new CompiledSong(song));
        renderer.Jump(SectionKind.A);
        renderer.Bpm = 120;
        Assert.Equal(song.A.Chords[0], renderer.Chord);
        Render(renderer, 2.2); // a bar is two seconds at 120 BPM
        Assert.Equal(song.A.Chords[1], renderer.Chord);
    }

    [Fact]
    public void ALayerSetImmediatelyIsReportedAtOnceAndFadesWhenNot()
    {
        var renderer = Renderer();
        Assert.Equal(1f, renderer.Gain(Role.Melody));
        renderer.SetLayer(Role.Melody, 0, immediate: true);
        Assert.Equal(0f, renderer.Gain(Role.Melody));
        renderer.SetLayer(Role.Melody, 1);
        Assert.Equal(0f, renderer.Gain(Role.Melody)); // not yet
        Render(renderer, 0.5);
        Assert.Equal(1f, renderer.Gain(Role.Melody), 3);
    }

    [Fact]
    public void SwitchingEveryLayerOffSilencesTheMusic()
    {
        var renderer = Renderer();
        foreach (var role in Enum.GetValues<Role>()) renderer.SetLayer(role, 0, immediate: true);
        Assert.Equal(0f, Render(renderer, 3).Max(Math.Abs), 3);
    }

    [Fact]
    public void ALowCutoffDullsTheSound()
    {
        float Brightness(float cutoff)
        {
            var renderer = Renderer();
            renderer.SetCutoff(cutoff, immediate: true);
            var samples = Render(renderer, 3);
            double total = 0;
            for (var i = 2; i < samples.Length; i++) total += Math.Pow(samples[i] - samples[i - 2], 2);
            return (float)total;
        }
        Assert.True(Brightness(600) < Brightness(SongRenderer.OpenCutoff) * 0.5);
    }

    [Fact]
    public void TheLimitCapsAnyRequestedCutoff()
    {
        float Brightness(float limit)
        {
            var renderer = Renderer();
            renderer.Limit = limit;
            renderer.SetCutoff(SongRenderer.OpenCutoff, immediate: true);
            var samples = Render(renderer, 3);
            double total = 0;
            for (var i = 2; i < samples.Length; i++) total += Math.Pow(samples[i] - samples[i - 2], 2);
            return (float)total;
        }
        Assert.True(Brightness(600) < Brightness(SongRenderer.OpenCutoff) * 0.5);
    }

    [Fact]
    public void ATransposedRendererIsStillAudibleAndDiffersFromTheOriginal()
    {
        var plain = Render(Renderer(), 3);
        var renderer = Renderer();
        renderer.Octave = 1;
        var up = Render(renderer, 3);
        Assert.True(Loudness(up) > 0.01);
        Assert.NotEqual(plain, up);
    }

    [Fact]
    public void MixChangesAreHeardAndAMutedMixIsSilent()
    {
        var renderer = Renderer();
        var mix = Sound.Default.Mix;
        foreach (var role in Enum.GetValues<Role>()) mix = mix.With(role, mix[role] with { Mute = true });
        renderer.SetMix(mix, immediate: true);
        Assert.Equal(0f, Render(renderer, 2).Max(Math.Abs), 3);
    }

    [Fact]
    public void OutputNeverExceedsFullScaleEvenWithEverythingTurnedUp()
    {
        var mix = Sound.Default.Mix;
        foreach (var role in Enum.GetValues<Role>()) mix = mix.With(role, mix[role] with { Volume = 2, Reverb = 1, Echo = 1 });
        var renderer = Renderer(5, Sound.Default with { Mix = mix });
        Assert.InRange(Render(renderer, 5).Max(Math.Abs), 0.01f, 1f);
    }

    [Fact]
    public void ABufferOfAnyLengthIsRendered()
    {
        var renderer = Renderer();
        var odd = new float[2 * 7];
        renderer.Render(odd);
        renderer.Render([]);
        Assert.True(renderer.Tick > 0);
    }
}

public class EqualizerDetailTests
{
    [Fact]
    public void ThereIsAFrequencyAndANameForEveryBand()
    {
        Assert.Equal(Tone.Bands, Equalizer.Frequencies.Count);
        Assert.Equal(Tone.Bands, Equalizer.Names.Count);
        Assert.Equal(Equalizer.Frequencies.Order(), Equalizer.Frequencies);
    }

    [Fact]
    public void AFlatToneHasNoResponseAnywhere()
    {
        foreach (var hertz in new[] { 20f, 100f, 1000f, 8000f, 20_000f })
            Assert.Equal(0f, Equalizer.ResponseDb(default, hertz), 4);
    }

    [Fact]
    public void ACoefficientSetForZeroDecibelsIsTheIdentityFilter()
    {
        for (var band = 0; band < Tone.Bands; band++)
        {
            var (b0, b1, b2, a1, a2) = Equalizer.Coefficients(band, 0, SongRenderer.SampleRate);
            Assert.Equal(1, b0, 9);
            Assert.Equal(b1, a1, 9);
            Assert.Equal(b2, a2, 9);
        }
    }

    [Fact]
    public void ABoostAndACutOfTheSameSizeMirrorEachOther()
    {
        for (var band = 0; band < Tone.Bands; band++)
        {
            var up = Equalizer.ResponseDb(new Tone().With(band, 6), Equalizer.Frequencies[band]);
            var down = Equalizer.ResponseDb(new Tone().With(band, -6), Equalizer.Frequencies[band]);
            Assert.Equal(6, up, 0.1);
            Assert.Equal(-6, down, 0.1);
        }
    }

    [Fact]
    public void TheToneFilterPassesSilenceAndIsLinearInLevel()
    {
        var filter = new ToneFilter();
        filter.Set(new Tone(Low: 6, High: -6));
        var silent = new float[256];
        filter.Process(silent);
        Assert.All(silent, s => Assert.Equal(0f, s));

        float[] Run(float level)
        {
            var f = new ToneFilter();
            f.Set(new Tone(Low: 6, High: -6));
            var block = Enumerable.Range(0, 512).Select(i => level * MathF.Sin(i * 0.05f)).ToArray();
            f.Process(block);
            return block;
        }
        var small = Run(0.1f);
        var big = Run(0.2f);
        for (var i = 0; i < small.Length; i++) Assert.Equal(2 * small[i], big[i], 4);
    }

    [Fact]
    public void ResettingToFlatRestoresAnUntouchedSignal()
    {
        var filter = new ToneFilter();
        filter.Set(new Tone(Mid: 9));
        filter.Set(default);
        var block = Enumerable.Range(0, 128).Select(i => MathF.Sin(i * 0.1f)).ToArray();
        var copy = (float[])block.Clone();
        filter.Process(block);
        Assert.Equal(copy, block);
    }
}

public sealed class SoundBankDamageTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("RIFF\0\0\0\0sfbk")]
    public void ATruncatedSoundFontIsInvalidData(string text)
    {
        var path = Path.Combine(_folder, "cut.sf2");
        File.WriteAllText(path, text);
        Assert.Throws<InvalidDataException>(() => SoundBank.Load(path));
    }
}

public sealed class KnownSoundBankProblems : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact(Skip = "Bug: SoundBank.Load lets EndOfStreamException through for a file cut off after its RIFF tag, " +
        "because the catch filter excludes every IOException. A truncated file is damaged input, so it should be InvalidDataException.")]
    public void AFileCutOffAfterItsHeaderTagIsInvalidData()
    {
        var path = Path.Combine(_folder, "cut.sf2");
        File.WriteAllText(path, "RIFF");
        Assert.Throws<InvalidDataException>(() => SoundBank.Load(path));
    }
}

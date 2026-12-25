// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio.Midi;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export.Tests;

public sealed class PackAndMidiTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    [Fact]
    public void OggHoldsTheSameSoundAndLoopTags()
    {
        var samples = new float[48_000 * 2];
        for (var i = 0; i < samples.Length; i++) samples[i] = 0.5f * MathF.Sin(MathF.Tau * 440 * (i / 2) / 48_000);
        AudioFile.Write(At("tone.ogg"), AudioFormat.Ogg, samples, 48_000, "note", (100, 40_000));

        var audio = OggVorbisDecoder.Decode(At("tone.ogg"));
        Assert.Equal((2, 48_000), (audio.Channels, audio.SampleRate));
        Assert.Equal(48_000, audio.Frames);
        Assert.Equal("100", audio.Tags["LOOPSTART"]);
        Assert.Equal("39900", audio.Tags["LOOPLENGTH"]);
        Assert.InRange(samples.Zip(audio.Samples, (a, b) => Math.Abs(a - b)).Average(), 0, 0.02f);
    }

    [Theory]
    [InlineData(AudioFormat.Wav)]
    [InlineData(AudioFormat.Ogg)]
    public void APackHasEveryFileItsManifestNames(AudioFormat format)
    {
        var written = GamePack.Export(Composer.Compose(4), _folder, format, bpm: 150);
        var read = PackManifest.Load(_folder);

        Assert.Equal(written.LoopStart, read.LoopStart);
        Assert.Equal((8, 7, Enum.GetValues<StingerKind>().Length), (read.States.Count, read.Stems.Count, read.Stingers.Count));
        Assert.All(
            [.. read.States.Values, .. read.Stems.Values, .. read.Stingers.Values, read.Outro, read.Break!, read.Midi],
            file => Assert.True(new FileInfo(At(file)).Length > 500, file));
    }

    [Fact]
    public void StemsPlayTheStatesOfThePack()
    {
        GamePack.Export(Composer.Compose(4), _folder, bpm: 150);

        static double Loudness(StemPlayer player, int frames)
        {
            var samples = new float[frames * 2];
            player.Render(samples);
            return Math.Sqrt(samples.Average(s => (double)s * s));
        }

        var quiet = StemPlayer.Load(_folder);
        var full = StemPlayer.Load(_folder, GameState.Combat);
        var before = Loudness(quiet, 96_000);
        Assert.True(Loudness(full, 96_000) > before * 1.1);

        quiet.SetState(GameState.Combat);
        Loudness(quiet, 1000);
        Assert.Equal(GameState.Exploration, quiet.State); // waiting for the bar
        Loudness(quiet, 96_000);
        Assert.Equal(GameState.Combat, quiet.State);

        // Far past the end of the files, it is still looping.
        for (var i = 0; i < 40; i++) Assert.True(Loudness(full, 96_000) > 0.01);
    }

    [Fact]
    public void AnOggPackPlaysLikeTheWavPackOfTheSameSong()
    {
        var song = Composer.Compose(4);
        GamePack.Export(song, At("wav"), AudioFormat.Wav, bpm: 150);
        GamePack.Export(song, At("ogg"), AudioFormat.Ogg, bpm: 150);

        var (wav, ogg) = (StemPlayer.Load(At("wav"), GameState.Combat), StemPlayer.Load(At("ogg"), GameState.Combat));
        Assert.True(ogg.HasBreak);
        var (a, b) = (new float[96_000], new float[96_000]);
        wav.Render(a);
        ogg.Render(b);

        double Rms(float[] s) => Math.Sqrt(s.Average(x => (double)x * x));
        double error = Math.Sqrt(a.Zip(b, (x, y) => (double)(x - y) * (x - y)).Average());
        Assert.True(Rms(b) > 0.01);
        Assert.True(error < Rms(a) * 0.3, $"error {error}, signal {Rms(a)}");

        // The loop, the break and a change of state all work from Ogg stems.
        Assert.True(ogg.PlayBreak(onBar: false));
        ogg.SetState(GameState.Exploration, onBar: false);
        var more = new float[96_000];
        for (var i = 0; i < 20; i++) ogg.Render(more);
        Assert.Equal(GameState.Exploration, ogg.State);
        Assert.Contains(more, s => s != 0);
    }

    [Fact]
    public void AnOggPackCompressedIntoOneFilePlaysAndItsStingersLoad()
    {
        var file = At("ogg.sndtrk");
        var manifest = GamePack.ExportArchive(Composer.Compose(4), file, AudioFormat.Ogg, bpm: 150);
        var samples = new float[48_000];
        StemPlayer.Load(file).Render(samples);
        Assert.Contains(samples, s => Math.Abs(s) > 0.001f);

        var (stinger, rate) = PackAudio.Read(file, manifest.Stingers.Values.First());
        Assert.Equal(48_000, rate);
        Assert.Contains(stinger, s => s != 0);
    }

    [Fact]
    public void AStemFileThatIsNeitherWavNorOggIsRefused()
    {
        GamePack.Export(Composer.Compose(4), _folder, AudioFormat.Wav, bpm: 150);
        var stem = At(PackManifest.Load(_folder).Stems["Drums"]);
        File.WriteAllBytes(stem, new byte[1000]);
        Assert.Throws<InvalidDataException>(() => StemPlayer.Load(_folder));
    }

    [Fact]
    public void APackCompressedIntoOneFileHoldsTheSameFilesAndPlays()
    {
        var file = At("theme.sndtrk");
        var written = GamePack.ExportArchive(Composer.Compose(4), file, bpm: 150);

        Assert.False(Directory.Exists(At("theme")));
        var read = PackManifest.Load(file);
        Assert.Equal(written.LoopStart, read.LoopStart);
        Assert.All([.. read.States.Values, .. read.Stems.Values, read.Outro, read.Break!], name =>
            Assert.True(PackManifest.ReadFile(file, name).Length > 500, name));
        var samples = new float[4800];
        StemPlayer.Load(file).Render(samples);
        Assert.Contains(samples, s => s != 0);
    }

    [Fact]
    public void AnArchiveCarriesAReadmeAndASetupFileButNoLibraries()
    {
        var file = At("kit.sndtrk");
        GamePack.ExportArchive(Composer.Compose(4), file, bpm: 150);

        using var zip = System.IO.Compression.ZipFile.OpenRead(file);
        var names = zip.Entries.Select(e => e.FullName).ToList();
        Assert.Contains(names, n => n.EndsWith("/README.md"));
        Assert.Contains(names, n => n.EndsWith("/SoundtrackSetup.cs"));
        Assert.DoesNotContain(names, n => n.EndsWith(".dll"));
        var setup = zip.Entries.First(e => e.FullName.EndsWith("/SoundtrackSetup.cs"));
        using var reader = new StreamReader(setup.Open());
        var code = reader.ReadToEnd();
        Assert.Contains("Exploration()", code);
        Assert.Contains("Combat()", code);
        Assert.Contains("PlayStinger", code);
        Assert.Contains("PlayBreak", code);
        var readme = zip.Entries.First(e => e.FullName.EndsWith("/README.md"));
        using var text = new StreamReader(readme.Open());
        var instructions = text.ReadToEnd();
        Assert.Contains("Get the libraries", instructions);
        Assert.Contains("break.wav", instructions);
    }

    [Fact]
    public void APackInOggGetsAReadmeAndASetupFile()
    {
        var file = At("ogg.sndtrk");
        GamePack.ExportArchive(Composer.Compose(4), file, AudioFormat.Ogg, bpm: 150);
        using var zip = System.IO.Compression.ZipFile.OpenRead(file);
        var names = zip.Entries.Select(e => e.FullName).ToList();
        Assert.Contains(names, n => n.EndsWith("/README.md"));
        Assert.Contains(names, n => n.EndsWith("/SoundtrackSetup.cs"));
    }

    [Theory]
    [InlineData("Adventure")]
    [InlineData("Rock")]
    public void ASongSurvivesMidiAndBack(string genre)
    {
        var song = Composer.Compose(9, genre);
        MidiFiles.Write(At("a.mid"), song);
        var back = MidiFiles.Read(At("a.mid"));

        Assert.Equal(song.Bpm, back.Bpm);
        foreach (var kind in Enum.GetValues<SectionKind>())
        {
            Assert.Equal(song[kind].Bars, back[kind].Bars);
            foreach (var role in Enum.GetValues<Role>())
                Assert.Equal(
                    song[kind][role].Notes.Select(n => (n.Start, n.Pitch)).Distinct().Order(),
                    back[kind][role].Notes.Select(n => (n.Start, n.Pitch)).Order());
        }
    }

    [Fact]
    public void AForeignMidiFileBecomesALoopingSong()
    {
        var events = new MidiEventCollection(1, 96);
        events.AddTrack();
        events.AddTrack();
        events.AddTrack();
        void Note(int track, int channel, int beat, int pitch)
        {
            var on = new NoteOnEvent(beat * 96, channel, pitch, 90, 96);
            events[track].Add(on);
            events[track].Add(on.OffEvent!);
        }
        events[0].Add(new TempoEvent(600_000, 0)); // 100 BPM
        int[] tune = [72, 74, 76, 77, 79, 77, 76, 72];
        for (var beat = 0; beat < 8; beat++)
        {
            Note(1, 1, beat, tune[beat]);
            Note(2, 2, beat, beat < 4 ? 48 : 43);
        }
        events.PrepareForExport();
        MidiFile.Export(At("f.mid"), events);

        var song = MidiFiles.Read(At("f.mid"));
        Assert.Equal((100, 0, Mode.Major), (song.Bpm, song.Tonic, song.Mode));
        Assert.Equal((1, 2, 2, 1), (song.Intro.Bars, song.A.Bars, song.B.Bars, song.Outro.Bars));
        Assert.Equal([0, 4], song.A.Chords);
        Assert.Equal(8, song.A[Role.Melody].Notes.Count);
        Assert.Equal(480, song.A[Role.Bass].Notes[1].Start);

        var renderer = new SongRenderer(new CompiledSong(song));
        var samples = new float[96_000 * 4];
        renderer.Render(samples);
        Assert.Contains(samples, s => Math.Abs(s) > 0.05f);
    }

    [Fact]
    public void ADamagedMidiFileIsReportedAsInvalidData()
    {
        File.WriteAllText(At("bad.mid"), "not MIDI at all");
        Assert.Throws<InvalidDataException>(() => MidiFiles.Read(At("bad.mid")));
    }

    [Fact]
    public void TheStemPlayerPlaysTheBreakAndThenReturnsToTheLoop()
    {
        var song = Composer.Compose(4);
        var manifest = GamePack.Export(song, _folder, bpm: 120);
        Assert.Equal("break.wav", manifest.Break);
        Assert.Equal(4 * 96_000, manifest.BreakFrames);

        var player = StemPlayer.Load(_folder);
        Assert.True(player.HasBreak);
        var plain = StemPlayer.Load(_folder);
        Assert.True(player.PlayBreak(onBar: false));

        // The first bar of the break is not the first bar of the song.
        var withBreak = new float[96_000 * 2];
        var without = new float[96_000 * 2];
        player.Render(withBreak);
        plain.Render(without);
        Assert.NotEqual(without, withBreak);

        // After the break the music carries on, and stays within range.
        var after = new float[96_000 * 2 * 4];
        player.Render(after);
        var next = new float[96_000 * 2];
        player.Render(next);
        Assert.Contains(next, s => Math.Abs(s) > 0.001f);
        Assert.All(next, s => Assert.InRange(s, -1f, 1f));
    }

    [Fact]
    public void APackWithoutABreakStillPlays()
    {
        var manifest = GamePack.Export(Composer.Compose(4), _folder, bpm: 120);
        (manifest with { Break = null, BreakFrames = 0 }).Save(_folder);

        var player = StemPlayer.Load(_folder);
        Assert.False(player.HasBreak);
        Assert.False(player.PlayBreak());
    }
}

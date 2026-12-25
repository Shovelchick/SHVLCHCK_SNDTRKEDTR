// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Buffers.Binary;
using System.Text;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export.Tests;

public sealed class AudioFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    private static float[] Tone(int frames) =>
        [.. Enumerable.Range(0, frames * 2).Select(i => 0.5f * MathF.Sin(i / 2 * 0.05f))];

    // Finds a chunk of a RIFF file by its id.
    private static (int Offset, int Size)? Chunk(byte[] file, string id)
    {
        for (var at = 12; at + 8 <= file.Length;)
        {
            var size = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at + 4));
            if (Encoding.ASCII.GetString(file, at, 4) == id) return (at + 8, size);
            at += 8 + size + (size & 1);
        }
        return null;
    }

    [Fact]
    public void ExtensionsFollowTheFormat()
    {
        Assert.Equal(".wav", AudioFile.Extension(AudioFormat.Wav));
        Assert.Equal(".ogg", AudioFile.Extension(AudioFormat.Ogg));
    }

    [Fact]
    public void ArgumentsAreChecked()
    {
        Assert.Throws<ArgumentException>(() => AudioFile.Write("", AudioFormat.Wav, Tone(10), 48_000, "c"));
        Assert.Throws<ArgumentNullException>(() => AudioFile.Write(At("a.wav"), AudioFormat.Wav, Tone(10), 48_000, null!));
    }

    [Theory]
    [InlineData(AudioFormat.Wav)]
    [InlineData(AudioFormat.Ogg)]
    public void AFileIsWrittenWholeAndNoTemporaryFileIsLeft(AudioFormat format)
    {
        var path = At("a" + AudioFile.Extension(format));
        File.WriteAllText(path, "old"); // replaced, not appended to
        AudioFile.Write(path, format, Tone(1000), 48_000, "c");

        Assert.True(new FileInfo(path).Length > 3);
        Assert.Equal([path], Directory.GetFiles(_folder));
    }

    [Fact]
    public void AWavFileHasAProperHeaderAndTheSamplesAsSixteenBitStereo()
    {
        var samples = Tone(1000);
        AudioFile.Write(At("a.wav"), AudioFormat.Wav, samples, 48_000, "hello");
        var file = File.ReadAllBytes(At("a.wav"));

        Assert.Equal("RIFF", Encoding.ASCII.GetString(file, 0, 4));
        Assert.Equal("WAVE", Encoding.ASCII.GetString(file, 8, 4));
        Assert.Equal(file.Length - 8, BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(4)));

        var fmt = Chunk(file, "fmt ")!.Value.Offset;
        Assert.Equal((1, 2, 48_000, 192_000, 4, 16), (
            BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(fmt)),
            BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(fmt + 2)),
            BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(fmt + 4)),
            BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(fmt + 8)),
            (int)BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(fmt + 12)),
            (int)BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(fmt + 14))));

        var (data, size) = Chunk(file, "data")!.Value;
        Assert.Equal(samples.Length * 2, size);
        for (var i = 0; i < samples.Length; i += 97)
            Assert.Equal((short)(samples[i] * short.MaxValue), BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(data + i * 2)));
    }

    [Fact]
    public void LoudSamplesAreClippedToFullScaleNotWrapped()
    {
        AudioFile.Write(At("a.wav"), AudioFormat.Wav, [5f, -5f, 1f, -1f], 48_000, "c");
        var file = File.ReadAllBytes(At("a.wav"));
        var data = Chunk(file, "data")!.Value.Offset;
        Assert.Equal(short.MaxValue, BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(data)));
        Assert.Equal(-short.MaxValue, BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(data + 2)));
        Assert.Equal(short.MaxValue, BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(data + 4)));
        Assert.Equal(-short.MaxValue, BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(data + 6)));
    }

    [Theory]
    [InlineData("even")] // text plus its terminator is odd, so it is padded
    [InlineData("odd!")]
    public void TheCommentIsStoredAsATerminatedPaddedInfoChunk(string comment)
    {
        AudioFile.Write(At("a.wav"), AudioFormat.Wav, Tone(10), 48_000, comment);
        var file = File.ReadAllBytes(At("a.wav"));
        Assert.Equal(0, file.Length % 2); // chunks always end on an even byte
        var (list, _) = Chunk(file, "LIST")!.Value;
        Assert.Equal("INFO", Encoding.ASCII.GetString(file, list, 4));
        Assert.Equal("ICMT", Encoding.ASCII.GetString(file, list + 4, 4));
        var length = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(list + 8));
        Assert.Equal(comment + "\0", Encoding.ASCII.GetString(file, list + 12, length));
    }

    [Fact]
    public void ALoopIsWrittenAsOneForwardLoopWhoseEndIsTheLastFrame()
    {
        AudioFile.Write(At("loop.wav"), AudioFormat.Wav, Tone(1000), 48_000, "c", (200, 900));
        var file = File.ReadAllBytes(At("loop.wav"));
        var (smpl, size) = Chunk(file, "smpl")!.Value;
        Assert.Equal(60, size);
        Assert.Equal(1_000_000_000 / 48_000, BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(smpl + 8)));
        Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(smpl + 28))); // one loop
        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(smpl + 40))); // forward
        Assert.Equal(200, BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(smpl + 44)));
        Assert.Equal(899, BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(smpl + 48)));
        Assert.Equal(file.Length - 8, BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(4)));
    }

    [Fact]
    public void WithoutALoopThereIsNoSampleChunk()
    {
        AudioFile.Write(At("a.wav"), AudioFormat.Wav, Tone(10), 48_000, "c");
        Assert.Null(Chunk(File.ReadAllBytes(At("a.wav")), "smpl"));
    }

    [Fact]
    public void ASilentEmptyFileIsStillAValidWav()
    {
        AudioFile.Write(At("e.wav"), AudioFormat.Wav, [], 48_000, "c");
        var file = File.ReadAllBytes(At("e.wav"));
        Assert.Equal(0, Chunk(file, "data")!.Value.Size);
    }

    [Fact]
    public void AnOggFileHasTheOggMagicTheCommentAndLoopTags()
    {
        AudioFile.Write(At("a.ogg"), AudioFormat.Ogg, Tone(5000), 48_000, "my comment", (1000, 4000));
        var file = File.ReadAllBytes(At("a.ogg"));
        Assert.Equal("OggS", Encoding.ASCII.GetString(file, 0, 4));
        var text = Encoding.Latin1.GetString(file);
        Assert.Contains("COMMENT=my comment", text);
        Assert.Contains("LOOPSTART=1000", text);
        Assert.Contains("LOOPLENGTH=3000", text);
    }

    [Fact]
    public void AnOggFileWithoutALoopHasNoLoopTags()
    {
        AudioFile.Write(At("a.ogg"), AudioFormat.Ogg, Tone(5000), 48_000, "c");
        Assert.DoesNotContain("LOOPSTART", Encoding.Latin1.GetString(File.ReadAllBytes(At("a.ogg"))));
    }

    [Fact]
    public void AnEmptyOggFileCanBeWritten()
    {
        AudioFile.Write(At("e.ogg"), AudioFormat.Ogg, [], 48_000, "c");
        Assert.Equal("OggS", Encoding.ASCII.GetString(File.ReadAllBytes(At("e.ogg")), 0, 4));
    }
}

public class PackKitTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static PackManifest Manifest(
        string[]? states = null, string[]? stingers = null, string stemFile = "stems/drums.wav", double bpm = 120,
        bool noStems = false) => new(
        PackManifest.CurrentVersion, bpm, 48_000, 1000, 5000,
        (states ?? ["exploration", "combat", "low health"]).ToDictionary(s => s, s => $"states/{s}.wav"),
        noStems ? [] : new() { ["Drums"] = stemFile },
        (stingers ?? ["Victory", "GameOver"]).ToDictionary(s => s, s => $"stingers/{s}.wav"),
        "outro.wav", "song.mid", "The notice.");

    private string Setup => File.ReadAllText(Path.Combine(_folder, PackKit.SetupName));

    private string Readme => File.ReadAllText(Path.Combine(_folder, PackKit.ReadmeName));

    [Fact]
    public void ArgumentsAreChecked()
    {
        Assert.Throws<ArgumentException>(() => PackKit.Write("", "Pack", Manifest()));
        Assert.Throws<ArgumentException>(() => PackKit.Write(_folder, " ", Manifest()));
        Assert.Throws<ArgumentNullException>(() => PackKit.Write(_folder, "Pack", null!));
    }

    [Fact]
    public void AWavPackGetsBothTheSetupFileAndTheReadme()
    {
        PackKit.Write(_folder, "Pack", Manifest());
        Assert.True(File.Exists(Path.Combine(_folder, "SoundtrackSetup.cs")));
        Assert.True(File.Exists(Path.Combine(_folder, "README.md")));
    }

    [Fact]
    public void ASetupFileHasAMethodForEachKnownStateThePackHolds()
    {
        PackKit.Write(_folder, "Pack", Manifest(states: ["exploration", "combat"]));
        Assert.Contains("public void Exploration() => _player.SetState(GameState.Exploration);", Setup);
        Assert.Contains("public void Combat() => _player.SetState(GameState.Combat);", Setup);
        Assert.DoesNotContain("LowHealth()", Setup);
    }

    [Fact]
    public void ASetupFileLoadsEveryStingerVersionAndNeverRepeatsOne()
    {
        GamePack.Export(Composer.Compose(2), _folder, AudioFormat.Wav, bpm: 240);
        PackKit.Write(_folder, "demo", PackManifest.Load(_folder));
        var setup = Setup;
        Assert.Contains("manifest.StingerVersions", setup);
        Assert.Contains("StingerPicker", setup);
        Assert.Contains("_picker.Next(name, versions.Length)", setup);
        Assert.Contains("public void PlayStinger(string name, int version)", setup);
        Assert.Contains("public void Failure() => PlayStinger(\"Failure\");", setup);
        Assert.Contains("public void Reinforcements() => PlayStinger(\"Reinforcements\");", setup);
    }

    [Fact]
    public void ASetupFileHasAMethodForEachStingerSoundOrderedByName()
    {
        PackKit.Write(_folder, "Pack", Manifest(stingers: ["Victory", "Checkpoint", "GameOver"]));
        var setup = Setup;
        Assert.Contains("public void Victory() => PlayStinger(\"Victory\");", setup);
        Assert.Contains("public void GameOver() => PlayStinger(\"GameOver\");", setup);
        Assert.True(setup.IndexOf("Checkpoint()", StringComparison.Ordinal) < setup.IndexOf("GameOver()", StringComparison.Ordinal));
        Assert.True(setup.IndexOf("GameOver()", StringComparison.Ordinal) < setup.IndexOf("Victory()", StringComparison.Ordinal));
    }

    [Fact]
    public void AStingerThatIsNotAValidMethodNameOrClashesWithAStateIsLeftToPlayStinger()
    {
        PackKit.Write(_folder, "Pack", Manifest(
            states: ["combat"], stingers: ["Boss Fight", "1st", "Combat", "Good-Bye", "Fine"]));
        var setup = Setup;
        Assert.DoesNotContain("Boss Fight()", setup);
        Assert.DoesNotContain("void 1st()", setup);
        Assert.DoesNotContain("Good-Bye()", setup);
        Assert.Equal(1, Count(setup, "void Combat()"));
        Assert.Contains("void Fine()", setup);
    }

    private static int Count(string text, string part)
    {
        var count = 0;
        for (var at = text.IndexOf(part, StringComparison.Ordinal); at >= 0;
            at = text.IndexOf(part, at + 1, StringComparison.Ordinal)) count++;
        return count;
    }

    [Fact]
    public void ASetupFileLoadsThePackAndOutputThroughTheLibraries()
    {
        PackKit.Write(_folder, "Pack", Manifest());
        Assert.Contains("StemPlayer.Load(pack)", Setup);
        Assert.Contains("new SoundtrackOutput(_player.Render)", Setup);
        Assert.Contains("using SHVLCHCK.Soundtrack.MonoGame;", Setup);
        Assert.DoesNotContain("\r", Setup); // generated with plain line feeds
    }

    [Fact]
    public void AnOggPackGetsTheSameSetupFileAndTheReadmeSaysItIsDecodedOnLoad()
    {
        PackKit.Write(_folder, "Pack", Manifest(stemFile: "stems/drums.ogg"));
        Assert.True(File.Exists(Path.Combine(_folder, PackKit.SetupName)));
        Assert.Contains("PackSounds.Load(pack, f)", Setup);
        Assert.Contains("Add it to your MonoGame game", Readme);
        Assert.Contains("decodes it while the pack loads", Readme);
        Assert.DoesNotContain("**WAV**", Readme);
    }

    [Fact]
    public void AWavPackReadmeDoesNotTalkAboutDecoding()
    {
        PackKit.Write(_folder, "Pack", Manifest());
        Assert.DoesNotContain("decodes it while", Readme);
    }

    [Fact]
    public void APackWithNoStemsGetsNoSetupFile()
    {
        PackKit.Write(_folder, "Pack", Manifest(noStems: true));
        Assert.False(File.Exists(Path.Combine(_folder, PackKit.SetupName)));
        Assert.True(File.Exists(Path.Combine(_folder, PackKit.ReadmeName)));
    }

    [Fact]
    public void ThePackNameAndFilesAreNamedInTheReadme()
    {
        PackKit.Write(_folder, "Overworld Theme", Manifest());
        var readme = Readme;
        Assert.StartsWith("# Overworld Theme", readme);
        Assert.Contains("`Overworld Theme.sndtrk`", readme);
        Assert.Contains("exploration, combat, low health", readme);
        Assert.Contains("Victory, GameOver", readme);
        Assert.Contains("`SoundtrackSetup.cs`", readme);
        Assert.Contains("`manifest.json`", readme);
    }

    [Fact]
    public void TheReadmeGivesTheLoopPointsAndBarLengthForAnyEngine()
    {
        PackKit.Write(_folder, "Pack", Manifest(bpm: 120));
        var readme = Readme;
        Assert.Contains("frame 5000 go back to frame 1000", readme);
        Assert.Contains("a bar is 96000 frames", readme);
        Assert.Contains("48000 Hz", readme);
        Assert.Contains("120 BPM", readme);
    }

    [Fact]
    public void TheReadmeEndsWithTheOwnershipNotice()
    {
        PackKit.Write(_folder, "Pack", Manifest());
        var readme = Readme;
        Assert.Contains("## The music is yours", readme);
        Assert.EndsWith("The notice.\n", readme);
        Assert.DoesNotContain("\r", readme);
    }

    [Fact]
    public void TheReadmeNamesTheVersionOfTheEditor()
    {
        PackKit.Write(_folder, "Pack", Manifest());
        Assert.Matches(@"SHVLCHCK Soundtrack Editor \d+\.\d+\.\d+\.\d+", Readme);
    }

    [Fact]
    public void WritingAgainReplacesTheFiles()
    {
        PackKit.Write(_folder, "First", Manifest());
        PackKit.Write(_folder, "Second", Manifest());
        Assert.StartsWith("# Second", Readme);
    }

    [Fact]
    public void ThePackKitFileNamesAreTheDocumentedOnes()
    {
        Assert.Equal("README.md", PackKit.ReadmeName);
        Assert.Equal("SoundtrackSetup.cs", PackKit.SetupName);
    }
}

public sealed class MidiFileDetailTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    private static int Notes(Song song, SectionKind kind, Role role) => song[kind][role].Notes.Count;

    [Fact]
    public void ArgumentsAreChecked()
    {
        Assert.Throws<ArgumentException>(() => MidiFiles.Write("", Composer.Compose(1)));
        Assert.Throws<ArgumentNullException>(() => MidiFiles.Write(At("a.mid"), null!));
        Assert.Throws<ArgumentException>(() => MidiFiles.Read(""));
    }

    [Theory]
    [InlineData("Adventure")]
    [InlineData("Rock")]
    public void ASongWrittenAndReadBackKeepsItsShapeAndTempo(string genre)
    {
        var song = Composer.Compose(14, genre);
        MidiFiles.Write(At("a.mid"), song);
        var back = MidiFiles.Read(At("a.mid"));
        Assert.Equal(song.Bpm, back.Bpm);
        foreach (var kind in Enum.GetValues<SectionKind>())
            Assert.Equal(song[kind].Bars, back[kind].Bars);
    }

    [Fact]
    public void ASongWrittenAndReadBackKeepsEveryNoteOfEveryPart()
    {
        var song = Composer.Compose(14);
        MidiFiles.Write(At("a.mid"), song);
        var back = MidiFiles.Read(At("a.mid"));
        foreach (var kind in Enum.GetValues<SectionKind>())
            foreach (var role in Enum.GetValues<Role>())
                Assert.Equal(Notes(song, kind, role), Notes(back, kind, role));
        Assert.Equal(song.A[Role.Melody].Notes.Select(n => (n.Start, n.Pitch)),
            back.A[Role.Melody].Notes.Select(n => (n.Start, n.Pitch)));
    }

    [Fact]
    public void ATempoGivenToWriteWinsOverTheSongsOwn()
    {
        MidiFiles.Write(At("a.mid"), Composer.Compose(14), bpm: 90);
        Assert.Equal(90, MidiFiles.Read(At("a.mid")).Bpm);
    }

    [Fact]
    public void ATempoOutsideTheEnginesRangeIsBroughtInside()
    {
        MidiFiles.Write(At("slow.mid"), Composer.Compose(14), bpm: 20);
        MidiFiles.Write(At("fast.mid"), Composer.Compose(14), bpm: 400);
        Assert.Equal(40, MidiFiles.Read(At("slow.mid")).Bpm);
        Assert.Equal(240, MidiFiles.Read(At("fast.mid")).Bpm);
    }

    [Fact]
    public void AReadSongHasNoSeedOrGeneratorVersionSoItIsNotRegenerated()
    {
        MidiFiles.Write(At("a.mid"), Composer.Compose(14));
        var back = MidiFiles.Read(At("a.mid"));
        Assert.Equal((0UL, 0), (back.Seed, back.GeneratorVersion));
    }

    [Fact]
    public void AMissingFileIsAnIoError() =>
        Assert.ThrowsAny<IOException>(() => MidiFiles.Read(At("missing.mid")));

    [Theory]
    [InlineData("")]
    [InlineData("not a midi file")]
    public void ADamagedFileIsInvalidData(string content)
    {
        File.WriteAllText(At("bad.mid"), content);
        Assert.Throws<InvalidDataException>(() => MidiFiles.Read(At("bad.mid")));
    }

    private static SHVLCHCK.Soundtrack.Audio.Midi.MidiEventCollection Collection() => new(1, 480);

    private string Save(SHVLCHCK.Soundtrack.Audio.Midi.MidiEventCollection events, string name = "f.mid")
    {
        events.PrepareForExport();
        SHVLCHCK.Soundtrack.Audio.Midi.MidiFile.Export(At(name), events);
        return At(name);
    }

    [Fact]
    public void AFileWithNoNotesIsInvalidData()
    {
        var events = Collection();
        events.AddTrack().Add(new SHVLCHCK.Soundtrack.Audio.Midi.TempoEvent(500_000, 0));
        Assert.Throws<InvalidDataException>(() => MidiFiles.Read(Save(events)));
    }

    [Fact]
    public void ASectionLongerThanTheLimitIsInvalidData()
    {
        var events = Collection();
        var track = events.AddTrack();
        var note = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(0, 1, 60, 90, 480);
        track.Add(note);
        track.Add(note.OffEvent!);
        var late = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(480L * 4 * 400, 1, 60, 90, 480);
        track.Add(late);
        track.Add(late.OffEvent!);
        Assert.Throws<InvalidDataException>(() => MidiFiles.Read(Save(events)));
    }

    [Fact]
    public void GeneralMidiDrumNotesFoldOntoTheEnginesFive()
    {
        var events = Collection();
        var track = events.AddTrack();
        // Channel 10 is drums: kick, snare variants, toms, cymbals and everything else.
        (int Gm, int Engine)[] folding = [(35, 36), (36, 36), (37, 38), (40, 38), (41, 45), (50, 45), (46, 46), (57, 46), (44, 42), (80, 42)];
        for (var i = 0; i < folding.Length; i++)
        {
            var hit = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(i * 480, 10, folding[i].Gm, 100, 120);
            track.Add(hit);
            track.Add(hit.OffEvent!);
        }
        var song = MidiFiles.Read(Save(events));
        Assert.Equal(folding.Select(f => f.Engine).Order(), song.A[Role.Drums].Notes.Select(n => n.Pitch).Order());
    }

    [Fact]
    public void UnnamedPitchedTracksBecomeBassHarmonyAndMelodyFromLowToHigh()
    {
        var events = Collection();
        foreach (var (channel, pitch) in new[] { (1, 84), (2, 36), (3, 60) })
        {
            var track = events.AddTrack();
            var note = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(0, channel, pitch, 90, 480);
            track.Add(note);
            track.Add(note.OffEvent!);
        }
        var song = MidiFiles.Read(Save(events));
        Assert.Equal(36, song.A[Role.Bass].Notes.Single().Pitch);
        Assert.Equal(60, song.A[Role.Harmony].Notes.Single().Pitch);
        Assert.Equal(84, song.A[Role.Melody].Notes.Single().Pitch);
    }

    [Fact]
    public void AFileWithoutTempoPlaysAtOneHundredTwentyAndOneTrackIsTheTune()
    {
        var events = Collection();
        var track = events.AddTrack();
        var note = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(0, 1, 60, 90, 480);
        track.Add(note);
        track.Add(note.OffEvent!);
        var song = MidiFiles.Read(Save(events));
        Assert.Equal(120, song.Bpm);
        Assert.Single(song.A[Role.Melody].Notes);
    }

    [Fact]
    public void ARepeatedNoteThatOverlapsItselfIsCutShort()
    {
        var events = Collection();
        var track = events.AddTrack();
        var first = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(0, 1, 60, 90, 960);
        var second = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(480, 1, 60, 90, 480);
        foreach (var e in new[] { first, second }) { track.Add(e); track.Add(e.OffEvent!); }
        var notes = MidiFiles.Read(Save(events)).A[Role.Melody].Notes;
        Assert.Equal(2, notes.Count);
        Assert.Equal(Music.TicksPerBeat, notes[0].Length);
    }

    [Fact]
    public void ATrackNamedForARoleKeepsThatRoleEvenWhenItIsTheHighest()
    {
        var events = Collection();
        var named = events.AddTrack();
        named.Add(new SHVLCHCK.Soundtrack.Audio.Midi.TextEvent("Bass", SHVLCHCK.Soundtrack.Audio.Midi.MetaEventType.SequenceTrackName, 0));
        var high = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(0, 1, 96, 90, 480);
        named.Add(high);
        named.Add(high.OffEvent!);
        var other = events.AddTrack();
        var low = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(0, 2, 40, 90, 480);
        other.Add(low);
        other.Add(low.OffEvent!);
        var song = MidiFiles.Read(Save(events));
        Assert.Equal(96, song.A[Role.Bass].Notes.Single().Pitch);
    }

    [Fact]
    public void TheKeyOfAMelodyInDMinorIsFoundAsDMinor()
    {
        var events = Collection();
        var track = events.AddTrack();
        int[] notes = [62, 64, 65, 67, 69, 70, 72, 62, 65, 69, 62, 65, 69, 62];
        for (var i = 0; i < notes.Length; i++)
        {
            var note = new SHVLCHCK.Soundtrack.Audio.Midi.NoteOnEvent(i * 480, 1, notes[i], 90, 480);
            track.Add(note);
            track.Add(note.OffEvent!);
        }
        var song = MidiFiles.Read(Save(events));
        Assert.Equal(2, song.Tonic);
        Assert.Contains(song.Mode, new[] { Mode.Minor, Mode.Dorian });
    }
}

public sealed class RenderingValidationTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void WavExporterChecksItsArguments()
    {
        var song = Composer.Compose(1);
        Assert.Throws<ArgumentNullException>(() => WavExporter.Render(null!, GameState.Combat));
        Assert.Throws<ArgumentNullException>(() => WavExporter.Render(song, null!));
        Assert.Throws<ArgumentException>(() => WavExporter.Export(song, GameState.Combat, "", "name"));
        Assert.Throws<ArgumentException>(() => WavExporter.Export(song, GameState.Combat, _folder, " "));
    }

    [Fact]
    public void ARenderIsAnIntroAndTwoPassesOfTheLoopAtTheGivenTempo()
    {
        var song = Composer.Compose(1);
        var (samples, intro) = WavExporter.Render(song, GameState.Combat, bpm: 240);
        var frames = (int)Math.Round(song.Intro.LengthTicks * 60.0 / (240 * Music.TicksPerBeat) * SongRenderer.SampleRate);
        Assert.Equal(frames, intro);
        var loop = (int)Math.Round((2 * song.A.LengthTicks + song.B.LengthTicks + song.C.LengthTicks) * 60.0 / (240 * Music.TicksPerBeat) * SongRenderer.SampleRate);
        Assert.Equal((intro + 2 * loop) * 2, samples.Length);
        Assert.True(samples.Max(Math.Abs) > 0.05f);
    }

    [Fact]
    public void ThePassesOfTheLoopMatchSoItLoopsSeamlessly()
    {
        var (samples, intro) = WavExporter.Render(Composer.Compose(1), GameState.Combat, bpm: 240);
        var loop = (samples.Length / 2 - intro) / 2;
        var first = samples.AsSpan((intro) * 2, loop * 2);
        var second = samples.AsSpan((intro + loop) * 2, loop * 2);
        // The second pass is the first one plus the tails of the notes carried over the seam.
        var difference = 0.0;
        for (var i = 0; i < first.Length; i++) difference += Math.Abs(first[i] - second[i]);
        Assert.True(difference / first.Length < 0.05);
    }

    [Fact]
    public void AStateThatMutesAPartRendersQuieterThanOneThatDoesNot()
    {
        var song = Composer.Compose(1);
        var open = new GameState("open", 1, SongRenderer.OpenCutoff, []);
        var muted = new GameState("muted", 1, SongRenderer.OpenCutoff, Enum.GetValues<Role>());
        Assert.Equal(0f, WavExporter.Render(song, muted, bpm: 240).Samples.Max(Math.Abs), 3);
        Assert.True(WavExporter.Render(song, open, bpm: 240).Samples.Max(Math.Abs) > 0.05f);
    }

    [Fact]
    public void ExportWritesTheFullAndTheLoopFileWithTheirLoopPoints()
    {
        var export = WavExporter.Export(Composer.Compose(1), GameState.Combat, Path.Combine(_folder, "out"), "theme", bpm: 240);
        Assert.Equal(Path.Combine(_folder, "out", "theme.wav"), export.FullPath);
        Assert.Equal(Path.Combine(_folder, "out", "theme-loop.wav"), export.LoopPath);
        Assert.True(new FileInfo(export.FullPath).Length > new FileInfo(export.LoopPath).Length);
        Assert.Contains("smpl", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(export.LoopPath)));
    }

    [Fact]
    public void GamePackChecksItsArguments()
    {
        var song = Composer.Compose(1);
        Assert.Throws<ArgumentNullException>(() => GamePack.Export(null!, _folder));
        Assert.Throws<ArgumentException>(() => GamePack.Export(song, ""));
        Assert.Throws<ArgumentException>(() => GamePack.ExportArchive(song, ""));
    }
}

public sealed class KnownMidiProblems : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void ATruncatedMidiFileIsInvalidData()
    {
        var path = Path.Combine(_folder, "cut.mid");
        File.WriteAllText(path, "MThd");
        Assert.Throws<InvalidDataException>(() => MidiFiles.Read(path));
    }
}

public sealed class GamePackStatesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void APackHoldsOneMixPerGivenStateNamedSafelyForAFile()
    {
        var song = Composer.Compose(2);
        var state = new GameState("Boss Fight!", 1, SongRenderer.OpenCutoff, []);
        var manifest = GamePack.Export(song, _folder, AudioFormat.Wav, bpm: 240, states: [state]);

        Assert.Equal(["Boss Fight!"], manifest.States.Keys);
        Assert.Equal("states/boss-fight-.wav", manifest.States["Boss Fight!"]);
        Assert.True(File.Exists(Path.Combine(_folder, "states", "boss-fight-.wav")));
        Assert.Equal(Enum.GetNames<Role>().Order(), manifest.Stems.Keys.Order());
        Assert.Equal(Enum.GetNames<StingerKind>().Order(), manifest.Stingers.Keys.Order());
        Assert.All(manifest.Stingers.Values.Append(manifest.Outro).Concat(manifest.Stems.Values),
            file => Assert.True(File.Exists(Path.Combine(_folder, file)), file));
        // Every stinger has all its versions as files, the first being the one listed on its own.
        Assert.Equal(Enum.GetNames<StingerKind>().Order(), manifest.StingerVersions!.Keys.Order());
        Assert.All(manifest.StingerVersions, pair =>
        {
            Assert.Equal(Stingers.Versions, pair.Value.Length);
            Assert.Equal(manifest.Stingers[pair.Key], pair.Value[0]);
            Assert.Equal(pair.Value.Length, pair.Value.Distinct().Count());
            Assert.All(pair.Value, file => Assert.True(File.Exists(Path.Combine(_folder, file)), file));
        });
        Assert.Equal(Enum.GetValues<StingerKind>().Length * Stingers.Versions, Directory.GetFiles(Path.Combine(_folder, "stingers")).Length);
        var reread = PackManifest.Load(_folder).StingerVersions!;
        Assert.All(manifest.StingerVersions, pair => Assert.Equal(pair.Value, reread[pair.Key]));
        Assert.True(File.Exists(Path.Combine(_folder, "song.mid")));
        Assert.Equal(240, manifest.Bpm);
        Assert.Equal(Ownership.Notice, manifest.Notice);
        Assert.Equal(manifest.Stems, PackManifest.Load(_folder).Stems);
    }

    [Fact]
    public void TheLoopPointsOfAPackSitAtTheSecondPassOfTheLoop()
    {
        var manifest = GamePack.Export(Composer.Compose(2), _folder, bpm: 240, states: [GameState.Combat]);
        var (samples, intro) = WavExporter.Render(Composer.Compose(2), GameState.Combat, 240);
        var loop = (samples.Length / 2 - intro) / 2;
        Assert.Equal((intro + loop, intro + 2 * loop), (manifest.LoopStart, manifest.LoopEnd));
    }
}

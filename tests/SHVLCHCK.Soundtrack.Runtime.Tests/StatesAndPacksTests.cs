// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime.Tests;

public class GameStateTests
{
    [Fact]
    public void TheBuiltInStatesHaveTheirNamesAndIntensities()
    {
        Assert.Equal(("exploration", 0.4f), (GameState.Exploration.Name, GameState.Exploration.Intensity));
        Assert.Equal(("combat", 1f), (GameState.Combat.Name, GameState.Combat.Intensity));
        Assert.Equal(("low health", 0.55f), (GameState.LowHealth.Name, GameState.LowHealth.Intensity));
        Assert.Equal(SongRenderer.OpenCutoff, GameState.Exploration.Cutoff);
        Assert.Equal(800f, GameState.LowHealth.Cutoff);
        Assert.Equal([Role.Melody, Role.CounterMelody], GameState.LowHealth.Muted);
        Assert.Equal([Role.CounterMelody], GameState.Combat.Muted);
        Assert.Empty(GameState.Boss.Muted);
    }

    [Theory]
    [InlineData(Role.Harmony, 0f)]
    [InlineData(Role.Bass, 0.15f)]
    [InlineData(Role.Melody, 0.3f)]
    [InlineData(Role.Drums, 0.5f)]
    [InlineData(Role.Percussion, 0.75f)]
    public void EachRoleComesInAtItsThreshold(Role role, float threshold)
    {
        Assert.Equal(threshold, Layers.Threshold(role));
        Assert.True(Layers.IsOn(role, threshold, wasOn: false));
        if (threshold > 0) Assert.False(Layers.IsOn(role, threshold - 0.01f, wasOn: false));
    }

    [Fact]
    public void ALayerThatWasOnStaysOnUntilIntensityFallsPastTheHysteresis()
    {
        var threshold = Layers.Threshold(Role.Drums);
        Assert.True(Layers.IsOn(Role.Drums, threshold - Layers.Hysteresis / 2, wasOn: true));
        Assert.False(Layers.IsOn(Role.Drums, threshold - Layers.Hysteresis / 2, wasOn: false));
        Assert.False(Layers.IsOn(Role.Drums, threshold - Layers.Hysteresis * 2, wasOn: true));
    }

    [Fact]
    public void HarmonyIsAlwaysOnUnlessMuted()
    {
        Assert.True(Layers.IsOn(Role.Harmony, 0, false));
        var quiet = new GameState("quiet", 0, 16_000, [Role.Harmony]);
        Assert.False(quiet.Plays(Role.Harmony, 1));
    }

    [Fact]
    public void AMutedRoleNeverPlaysWhateverTheIntensity()
    {
        Assert.False(GameState.LowHealth.Plays(Role.Melody, 1));
        Assert.True(GameState.LowHealth.Plays(Role.Bass, 0.55f));
    }

    [Fact]
    public void PlaysLooksAtTheGivenIntensityNotTheStates()
    {
        Assert.False(GameState.Exploration.Plays(Role.Drums, 0.4f));
        Assert.True(GameState.Exploration.Plays(Role.Drums, 0.9f));
    }

    [Fact]
    public void ABossStatePlaysEveryLayer() =>
        Assert.All(Enum.GetValues<Role>(), role => Assert.True(GameState.Boss.Plays(role, GameState.Boss.Intensity)));

    [Fact]
    public void AMusicEventIsAPlainValue()
    {
        var one = new MusicEvent(MusicEventKind.Beat, "", 1, 2);
        Assert.Equal(one, new MusicEvent(MusicEventKind.Beat, "", 1, 2));
        Assert.NotEqual(one, one with { Beat = 3 });
        Assert.Equal(5, Enum.GetValues<MusicEventKind>().Length);
    }
}

public sealed class PackManifestTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    internal static PackManifest Sample(double bpm = 120, int start = 100, int end = 200) => new(
        PackManifest.CurrentVersion, bpm, SongRenderer.SampleRate, start, end,
        new() { ["exploration"] = "states/exploration.wav" },
        new() { ["Drums"] = "stems/drums.wav" },
        new() { ["Victory"] = "stingers/victory.wav" },
        "outro.wav", "song.mid", "notice");

    [Fact]
    public void AManifestSurvivesSavingToAFolderAndLoading()
    {
        var manifest = Sample();
        manifest.Save(_folder);
        var loaded = PackManifest.Load(_folder);
        Assert.Equal((manifest.Version, manifest.Bpm, manifest.SampleRate, manifest.LoopStart, manifest.LoopEnd),
            (loaded.Version, loaded.Bpm, loaded.SampleRate, loaded.LoopStart, loaded.LoopEnd));
        Assert.Equal(manifest.States, loaded.States);
        Assert.Equal(manifest.Stems, loaded.Stems);
        Assert.Equal(manifest.Stingers, loaded.Stingers);
        Assert.Equal(("outro.wav", "song.mid", "notice"), (loaded.Outro, loaded.Midi, loaded.Notice));
    }

    [Fact]
    public void TheManifestIsIndentedCamelCaseJsonInItsOwnFile()
    {
        Sample().Save(_folder);
        var text = File.ReadAllText(Path.Combine(_folder, PackManifest.FileName));
        Assert.Contains("\n  \"loopStart\": 100", text);
        Assert.Equal("manifest.json", PackManifest.FileName);
        Assert.Equal(".sndtrk", PackManifest.ArchiveExtension);
    }

    [Fact]
    public void SaveAndLoadRefuseABlankPath()
    {
        Assert.Throws<ArgumentException>(() => Sample().Save(""));
        Assert.Throws<ArgumentException>(() => PackManifest.Load(" "));
        Assert.Throws<ArgumentException>(() => PackManifest.ReadFile("", "a"));
        Assert.Throws<ArgumentException>(() => PackManifest.ReadFile(_folder, ""));
    }

    [Theory]
    [InlineData("version", 2)]
    [InlineData("version", 0)]
    [InlineData("bpm", 0)]
    [InlineData("bpm", -10)]
    [InlineData("loopStart", -1)]
    [InlineData("loopEnd", 100)] // not after the start
    [InlineData("loopEnd", 50)]
    public void AManifestThisVersionCannotReadIsInvalidData(string field, int value)
    {
        Sample().Save(_folder);
        var path = Path.Combine(_folder, PackManifest.FileName);
        var node = JsonNode.Parse(File.ReadAllText(path))!;
        node[field] = value;
        File.WriteAllText(path, node.ToJsonString());
        Assert.Throws<InvalidDataException>(() => PackManifest.Load(_folder));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{\"version\":1}")]
    public void ADamagedManifestIsInvalidData(string text)
    {
        File.WriteAllText(Path.Combine(_folder, PackManifest.FileName), text);
        Assert.Throws<InvalidDataException>(() => PackManifest.Load(_folder));
    }

    [Fact]
    public void AFolderWithoutAManifestIsAnIoError() =>
        Assert.ThrowsAny<IOException>(() => PackManifest.Load(_folder));

    [Fact]
    public void FilesAreReadFromAFolder()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "stems"));
        File.WriteAllBytes(Path.Combine(_folder, "stems", "a.bin"), [1, 2, 3]);
        Assert.Equal([1, 2, 3], PackManifest.ReadFile(_folder, "stems/a.bin"));
    }

    [Theory]
    [InlineData("../outside.wav")]
    [InlineData("stems/../../outside.wav")]
    public void AFileNameThatLeavesTheFolderIsRefused(string name)
    {
        File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(_folder)!, "outside.wav"), [1]);
        try { Assert.Throws<InvalidDataException>(() => PackManifest.ReadFile(_folder, name)); }
        finally { File.Delete(Path.Combine(Path.GetDirectoryName(_folder)!, "outside.wav")); }
    }

    [Fact]
    public void AFullPathAsAFileNameIsRefused()
    {
        var outside = Path.Combine(Path.GetTempPath(), $"shvlchck-outside-{Guid.NewGuid():N}.wav");
        File.WriteAllBytes(outside, [1]);
        try { Assert.Throws<InvalidDataException>(() => PackManifest.ReadFile(_folder, outside)); }
        finally { File.Delete(outside); }
    }

    [Fact]
    public void AMissingStemInAFolderPackIsAnIoErrorNotABundle()
    {
        var wav = StemPlayerTests.Wav(200, _ => 0);
        File.WriteAllBytes(Path.Combine(_folder, "drums.wav"), wav);
        var manifest = new PackManifest(PackManifest.CurrentVersion, 120, 48_000, 0, 100,
            new() { ["exploration"] = "x.wav" }, new() { ["Drums"] = "drums.wav", ["Bass"] = "gone.wav", ["99"] = "none.wav" },
            [], "o.wav", "s.mid", "n");
        manifest.Save(_folder);
        Assert.ThrowsAny<IOException>(() => StemPlayer.Load(_folder));
    }

    private string Zip(params (string Name, byte[] Bytes)[] entries)
    {
        var path = Path.Combine(_folder, Guid.NewGuid().ToString("N") + PackManifest.ArchiveExtension);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (name, bytes) in entries)
        {
            using var stream = zip.CreateEntry(name).Open();
            stream.Write(bytes);
        }
        return path;
    }

    [Fact]
    public void FilesAreReadFromTheTopOfAnArchive() =>
        Assert.Equal([7], PackManifest.ReadFile(Zip(("stems/a.bin", [7])), "stems/a.bin"));

    [Fact]
    public void FilesAreReadFromTheOneFolderThatWasCompressed() =>
        Assert.Equal([9], PackManifest.ReadFile(Zip(("MyPack/stems/a.bin", [9])), "stems/a.bin"));

    [Fact]
    public void AnArchiveWithBackslashesInItsNamesIsStillRead() =>
        Assert.Equal([5], PackManifest.ReadFile(Zip(("stems\\a.bin", [5])), "stems/a.bin"));

    [Fact]
    public void ATopLevelFileIsPreferredToAFolderedOne() =>
        Assert.Equal([1], PackManifest.ReadFile(Zip(("a.bin", [1]), ("other/a.bin", [2])), "a.bin"));

    [Fact]
    public void AFileMissingFromAnArchiveIsInvalidData() =>
        Assert.Throws<InvalidDataException>(() => PackManifest.ReadFile(Zip(("a.bin", [1])), "b.bin"));

    [Fact]
    public void AManifestInsideAnArchiveIsLoaded()
    {
        Sample().Save(_folder);
        var bytes = File.ReadAllBytes(Path.Combine(_folder, PackManifest.FileName));
        Assert.Equal(120, PackManifest.Load(Zip(("Pack/manifest.json", bytes))).Bpm);
    }
}

public sealed class StemPlayerTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // A 16 bit stereo file in which every frame is one of the values: the first part, then the rest.
    internal static byte[] Wav(int frames, Func<int, short> value, short channels = 2, int rate = SongRenderer.SampleRate,
        short bits = 16, bool extraChunk = false)
    {
        var data = new byte[frames * channels * 2];
        for (var i = 0; i < frames; i++)
            for (var c = 0; c < channels; c++)
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan((i * channels + c) * 2), value(i));
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        var extra = extraChunk ? 8 + 4 : 0;
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(4 + (8 + 16) + extra + (8 + data.Length));
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(channels);
        writer.Write(rate);
        writer.Write(rate * channels * 2);
        writer.Write((short)(channels * 2));
        writer.Write(bits);
        if (extraChunk)
        {
            writer.Write(Encoding.ASCII.GetBytes("junk"));
            writer.Write(4);
            writer.Write(0);
        }
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(data.Length);
        writer.Write(data);
        return stream.ToArray();
    }

    private string Pack(Dictionary<string, byte[]> stems, PackManifest? manifest = null)
    {
        var folder = Directory.CreateTempSubdirectory("pack").FullName;
        Directory.CreateDirectory(Path.Combine(folder, "stems"));
        var names = new Dictionary<string, string>();
        foreach (var (name, bytes) in stems)
        {
            names[name] = $"stems/{name.ToLowerInvariant()}.wav";
            File.WriteAllBytes(Path.Combine(folder, names[name]), bytes);
        }
        ((manifest ?? PackManifestTests.Sample()) with { Stems = names }).Save(folder);
        return folder;
    }

    private static float Last(StemPlayer player, int frames)
    {
        var buffer = new float[frames * 2];
        player.Render(buffer);
        return buffer[^2];
    }

    private static short Level(float amount) => (short)(amount * 32768);

    [Fact]
    public void TheExplorationLayersPlayAndTheDrumsWaitForCombat()
    {
        var folder = Pack(new()
        {
            ["Harmony"] = Wav(400, _ => Level(0.1f)),
            ["Bass"] = Wav(400, _ => Level(0.2f)),
            ["Melody"] = Wav(400, _ => Level(0.05f)),
            ["Drums"] = Wav(400, _ => Level(0.3f)),
        });
        try
        {
            var player = StemPlayer.Load(folder);
            Assert.Same(GameState.Exploration, player.State);
            Assert.Equal(0.35f, Last(player, 300), 0.01f); // not the drums

            player.SetState(GameState.Combat, onBar: false);
            Last(player, SongRenderer.SampleRate / 2); // the fade takes a quarter of a second
            Assert.Same(GameState.Combat, player.State);
            Assert.Equal(0.65f, Last(player, 300), 0.01f);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void AChangeOnTheBarWaitsForTheBarLine()
    {
        var folder = Pack(new() { ["Harmony"] = Wav(400, _ => Level(0.1f)) },
            PackManifestTests.Sample(bpm: 120, start: 100, end: 400));
        try
        {
            var player = StemPlayer.Load(folder);
            Last(player, 10);
            player.SetState(GameState.Combat); // on the bar by default
            Last(player, 10);
            Assert.Same(GameState.Exploration, player.State);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void ThePlayerLoopsBackToTheLoopStartAfterTheLoopEnd()
    {
        // The intro (frames 0 to 99) is quiet, the loop (100 to 199) louder.
        var folder = Pack(new() { ["Harmony"] = Wav(200, i => Level(i < 100 ? 0.1f : 0.4f)) },
            PackManifestTests.Sample(start: 100, end: 200));
        try
        {
            var player = StemPlayer.Load(folder);
            var buffer = new float[2 * 1000];
            player.Render(buffer);
            Assert.Equal(0.1f, buffer[2 * 90], 0.02f);
            Assert.Equal(0.4f, buffer[2 * 190], 0.02f);
            Assert.Equal(0.4f, buffer[2 * 900], 0.02f); // many passes of the loop later, never the intro again
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void ALoopEndPastTheStemsIsCutToTheirLength()
    {
        var folder = Pack(new() { ["Harmony"] = Wav(200, i => Level(i < 100 ? 0.1f : 0.4f)) },
            PackManifestTests.Sample(start: 100, end: 100_000));
        try
        {
            var player = StemPlayer.Load(folder);
            var buffer = new float[2 * 1000];
            player.Render(buffer);
            Assert.Equal(0.4f, buffer[2 * 900], 0.02f);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void ShorterStemsSetTheLengthOfAll()
    {
        var folder = Pack(new()
        {
            ["Harmony"] = Wav(1000, _ => Level(0.1f)),
            ["Bass"] = Wav(300, _ => Level(0.1f)),
        }, PackManifestTests.Sample(start: 100, end: 900));
        try
        {
            var player = StemPlayer.Load(folder);
            var buffer = new float[2 * 3000];
            player.Render(buffer); // reading past the shortest would throw
            Assert.All(buffer, s => Assert.InRange(s, -1f, 1f));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void AWavWithAnExtraChunkBeforeItsDataIsRead()
    {
        var folder = Pack(new() { ["Harmony"] = Wav(300, _ => Level(0.2f), extraChunk: true) });
        try
        {
            Assert.Equal(0.2f, Last(StemPlayer.Load(folder), 250), 0.02f);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void TheInitialStateIsUsed()
    {
        var folder = Pack(new() { ["Harmony"] = Wav(300, _ => Level(0.1f)), ["Drums"] = Wav(300, _ => Level(0.2f)) });
        try
        {
            var player = StemPlayer.Load(folder, GameState.Combat);
            Assert.Same(GameState.Combat, player.State);
            Assert.Equal(0.3f, Last(player, 250), 0.02f);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void OutputIsClampedToFullScale()
    {
        var folder = Pack(new()
        {
            ["Harmony"] = Wav(300, _ => short.MaxValue),
            ["Bass"] = Wav(300, _ => short.MaxValue),
            ["Melody"] = Wav(300, _ => short.MaxValue),
        });
        try
        {
            var buffer = new float[2 * 250];
            StemPlayer.Load(folder).Render(buffer);
            Assert.All(buffer, s => Assert.InRange(s, -1f, 1f));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void LoadRefusesABlankPathAndSetStateANullState()
    {
        Assert.Throws<ArgumentException>(() => StemPlayer.Load(""));
        var folder = Pack(new() { ["Harmony"] = Wav(300, _ => 0) });
        try
        {
            Assert.Throws<ArgumentNullException>(() => StemPlayer.Load(folder).SetState(null!));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void APackWithoutStemsIsInvalidData()
    {
        var folder = Pack(new());
        try { Assert.Throws<InvalidDataException>(() => StemPlayer.Load(folder)); }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void StemsNamedForNoRoleAreIgnoredSoOnlyThoseMakeAnEmptyPack()
    {
        var folder = Pack(new() { ["Guitar"] = Wav(300, _ => 0) });
        try { Assert.Throws<InvalidDataException>(() => StemPlayer.Load(folder)); }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void StemsAtAnotherSampleRateAreRefused()
    {
        var folder = Pack(new() { ["Harmony"] = Wav(300, _ => 0) }, PackManifestTests.Sample() with { SampleRate = 44_100 });
        try { Assert.Throws<InvalidDataException>(() => StemPlayer.Load(folder)); }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void StemsShorterThanTheLoopStartAreRefused()
    {
        var folder = Pack(new() { ["Harmony"] = Wav(50, _ => 0) }, PackManifestTests.Sample(start: 100, end: 200));
        try { Assert.Throws<InvalidDataException>(() => StemPlayer.Load(folder)); }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Theory]
    [InlineData(1, 16)] // mono
    [InlineData(2, 8)] // 8 bit
    public void OnlySixteenBitStereoIsAccepted(short channels, short bits)
    {
        var folder = Pack(new() { ["Harmony"] = Wav(300, _ => 0, channels, bits: bits) });
        try { Assert.Throws<InvalidDataException>(() => StemPlayer.Load(folder)); }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Theory]
    [InlineData("")]
    [InlineData("RIFF")]
    [InlineData("this is not a wav file at all")]
    public void NonWavStemsAreInvalidData(string text)
    {
        var folder = Pack(new() { ["Harmony"] = Encoding.ASCII.GetBytes(text) });
        try { Assert.Throws<InvalidDataException>(() => StemPlayer.Load(folder)); }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void ATruncatedWavIsInvalidData()
    {
        var bytes = Wav(300, _ => 0);
        var folder = Pack(new() { ["Harmony"] = bytes[..60] });
        try { Assert.Throws<InvalidDataException>(() => StemPlayer.Load(folder)); }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void APackInAnArchiveIsPlayedLikeAFolder()
    {
        var folder = Pack(new() { ["Harmony"] = Wav(300, _ => Level(0.2f)) });
        var archive = Path.Combine(_folder, "p" + PackManifest.ArchiveExtension);
        try
        {
            ZipFile.CreateFromDirectory(folder, archive, CompressionLevel.Fastest, includeBaseDirectory: true);
            Assert.Equal(0.2f, Last(StemPlayer.Load(archive), 250), 0.02f);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}

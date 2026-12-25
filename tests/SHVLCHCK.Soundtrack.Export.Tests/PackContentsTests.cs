// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export.Tests;

public sealed class PackContentsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    private static readonly Song Song = Composer.Compose(2);

    // Only the exploration mix and nothing else.
    private static PackContents MainThemeOnly(IEnumerable<GameState> states) => new()
    {
        ExcludedStates = states.Where(s => s.Name != GameState.Exploration.Name).Select(s => s.Name).ToHashSet(),
        ExcludedStems = Enum.GetValues<Role>().ToHashSet(),
        ExcludedStingers = Enum.GetValues<StingerKind>().ToHashSet(),
        Outro = false, Break = false, Midi = false,
    };

    private static readonly GameState[] AllStates =
        [GameState.Exploration, GameState.Combat, GameState.LowHealth, GameState.Safe, GameState.Stealth, GameState.Chase, GameState.Boss, GameState.Paused];

    [Fact]
    public void EverythingIsIncludedUnlessLeftOut()
    {
        var all = PackContents.All;
        Assert.All(AllStates, s => Assert.True(all.Includes(s)));
        Assert.All(Enum.GetValues<Role>(), r => Assert.True(all.Includes(r)));
        Assert.All(Enum.GetValues<StingerKind>(), k => Assert.True(all.Includes(k)));
        Assert.True(all.Outro && all.Break && all.Midi);
        Assert.False(all.IsEmpty(AllStates));
    }

    [Fact]
    public void ApackIsEmptyOnlyWhenNothingIsChosen()
    {
        var nothing = MainThemeOnly(AllStates) with { ExcludedStates = AllStates.Select(s => s.Name).ToHashSet() };
        Assert.True(nothing.IsEmpty(AllStates));
        Assert.False((nothing with { Midi = true }).IsEmpty(AllStates));
        Assert.False(MainThemeOnly(AllStates).IsEmpty(AllStates));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("  ", false)]
    [InlineData("not-included-in-game-pack", false)]
    [InlineData("stems/drums.wav", true)]
    public void OnlyARealFileNameCountsAsIncluded(string? entry, bool expected) =>
        Assert.Equal(expected, PackManifest.IsIncluded(entry));

    [Fact]
    public void AMainThemeOnlyPackWritesOneMixAndNamesTheRestAsNotIncluded()
    {
        var manifest = GamePack.Export(Song, _folder, AudioFormat.Wav, bpm: 240, states: AllStates, contents: MainThemeOnly(AllStates));

        Assert.Equal("states/exploration.wav", manifest.States["exploration"]);
        Assert.All(manifest.States.Where(s => s.Key != "exploration"), s => Assert.Equal(PackManifest.NotIncluded, s.Value));
        Assert.All(manifest.Stems.Values, v => Assert.Equal(PackManifest.NotIncluded, v));
        Assert.All(manifest.Stingers.Values, v => Assert.Equal(PackManifest.NotIncluded, v));
        Assert.Equal((PackManifest.NotIncluded, PackManifest.NotIncluded, PackManifest.NotIncluded, 0),
            (manifest.Outro, manifest.Break, manifest.Midi, manifest.BreakFrames));
        Assert.Empty(manifest.StingerVersions!);

        // Every key is still there, and the file holds exactly the one mix and the manifest.
        Assert.Equal(8, manifest.States.Count);
        Assert.Equal(Enum.GetNames<Role>().Order(), manifest.Stems.Keys.Order());
        Assert.Equal(Enum.GetNames<StingerKind>().Order(), manifest.Stingers.Keys.Order());
        Assert.Equal(["manifest.json", "states"], Directory.GetFileSystemEntries(_folder).Select(Path.GetFileName).Order());
        Assert.Single(Directory.GetFiles(At("states")));

        var reread = PackManifest.Load(_folder);
        Assert.Equal(manifest.States, reread.States);
        Assert.Contains("\"not-included-in-game-pack\"", File.ReadAllText(At("manifest.json")));
    }

    [Fact]
    public void LoopPointsDoNotDependOnWhatIsIncluded()
    {
        var full = Directory.CreateTempSubdirectory("shvlchck").FullName;
        try
        {
            var all = GamePack.Export(Song, full, AudioFormat.Wav, bpm: 240, states: [GameState.Combat],
                contents: new PackContents { ExcludedStems = Enum.GetValues<Role>().ToHashSet(), ExcludedStingers = Enum.GetValues<StingerKind>().ToHashSet() });
            var none = GamePack.Export(Song, _folder, AudioFormat.Wav, bpm: 240, states: [GameState.Combat],
                contents: MainThemeOnly([GameState.Combat]) with { ExcludedStates = new HashSet<string> { "combat" } });
            var (samples, intro) = WavExporter.Render(Song, GameState.Combat, 240);
            var loop = (samples.Length / 2 - intro) / 2;
            Assert.Equal((intro + loop, intro + 2 * loop), (none.LoopStart, none.LoopEnd));
            Assert.Equal((all.LoopStart, all.LoopEnd), (none.LoopStart, none.LoopEnd));
            Assert.Equal(none, PackManifest.Load(_folder) with { StateSettings = null, LayerSettings = null }, new ManifestFieldsComparer());
        }
        finally
        {
            Directory.Delete(full, recursive: true);
        }
    }

    // Compares the fields a pack with nothing in it can differ on.
    private sealed class ManifestFieldsComparer : IEqualityComparer<PackManifest>
    {
        public bool Equals(PackManifest? x, PackManifest? y) =>
            x is not null && y is not null && (x.LoopStart, x.LoopEnd, x.Bpm) == (y.LoopStart, y.LoopEnd, y.Bpm);

        public int GetHashCode(PackManifest obj) => obj.LoopStart;
    }

    [Fact]
    public void APackWithNoStemsCannotBePlayedByTheStemPlayerButSaysWhy()
    {
        GamePack.Export(Song, _folder, AudioFormat.Wav, bpm: 240, states: AllStates, contents: MainThemeOnly(AllStates));
        var error = Assert.Throws<InvalidDataException>(() => StemPlayer.Load(_folder));
        Assert.Contains("no stems", error.Message);
    }

    [Fact]
    public void ALeftOutPartIsSilentAndALeftOutBreakOrStingerDoesNothing()
    {
        var contents = new PackContents
        {
            ExcludedStems = new HashSet<Role> { Role.Melody, Role.Drums },
            ExcludedStingers = Enum.GetValues<StingerKind>().Where(k => k != StingerKind.Victory).ToHashSet(),
            Break = false,
            Outro = false,
        };
        var manifest = GamePack.Export(Song, _folder, AudioFormat.Wav, bpm: 240, states: [GameState.Combat], contents: contents);
        Assert.Equal(PackManifest.NotIncluded, manifest.Stems["Melody"]);
        Assert.Equal(PackManifest.NotIncluded, manifest.Stingers["Danger"]);
        Assert.Equal(["Victory"], manifest.StingerVersions!.Keys);
        Assert.Equal(Stingers.Versions, Directory.GetFiles(At("stingers")).Length);

        var player = StemPlayer.Load(_folder, GameState.Combat);
        Assert.False(player.HasBreak);
        Assert.False(player.PlayBreak());
        var buffer = new float[96_000 * 2];
        player.Render(buffer);
        Assert.Contains(buffer, s => Math.Abs(s) > 0.001f);
        // Asking for a state by name still works, as every state's settings stay in the pack.
        player.SetStateByName("combat");
    }

    [Fact]
    public void TheSetupFileAndReadmeOfAPartialPackSayWhatIsLeftOut()
    {
        var contents = new PackContents
        {
            ExcludedStates = new HashSet<string> { "combat" },
            ExcludedStingers = new HashSet<StingerKind> { StingerKind.Danger },
            Break = false,
        };
        var archive = At("pack.sndtrk");
        GamePack.ExportArchive(Song, archive, AudioFormat.Ogg, bpm: 240, states: [GameState.Exploration, GameState.Combat], contents: contents);

        var setup = System.Text.Encoding.UTF8.GetString(PackManifest.ReadFile(archive, "SoundtrackSetup.cs"));
        var readme = System.Text.Encoding.UTF8.GetString(PackManifest.ReadFile(archive, "README.md"));
        Assert.Contains("if (!PackManifest.IsIncluded(file)) continue;", setup);
        Assert.Contains("public bool PlayBreak(bool onBar = true)", setup);
        Assert.Contains("This pack leaves it out, so this does nothing.", setup);
        Assert.Contains("public void Combat() => _player.SetState(GameState.Combat);", setup);
        Assert.Contains("## Left out of this pack", readme);
        Assert.Contains("- **Stingers:** Danger", readme);
        Assert.Contains("- **States (mixes):** combat", readme);
        Assert.Contains("- **Break**", readme);
        Assert.Contains("not-included-in-game-pack", readme);
        Assert.DoesNotContain("quiet four bar break, to play", readme);
        Assert.DoesNotContain("- **MIDI file**", readme);
    }

    [Fact]
    public void AFullPackHasNoLeftOutSectionAndAMainThemePackHasNoSetupFile()
    {
        var full = At("full.sndtrk");
        GamePack.ExportArchive(Song, full, AudioFormat.Ogg, bpm: 240, states: [GameState.Exploration]);
        Assert.DoesNotContain("Left out of this pack", System.Text.Encoding.UTF8.GetString(PackManifest.ReadFile(full, "README.md")));

        var small = At("small.sndtrk");
        GamePack.ExportArchive(Song, small, AudioFormat.Ogg, bpm: 240, states: AllStates, contents: MainThemeOnly(AllStates));
        Assert.Throws<InvalidDataException>(() => PackManifest.ReadFile(small, "SoundtrackSetup.cs"));
        var readme = System.Text.Encoding.UTF8.GetString(PackManifest.ReadFile(small, "README.md"));
        Assert.Contains("This pack has no stems", readme);
        Assert.Contains("- **Outro**", readme);
    }

    [Fact]
    public void TheEstimateMatchesWhatAWavPackActuallyWeighs()
    {
        var states = new[] { GameState.Exploration, GameState.Combat };
        var contents = new PackContents
        {
            ExcludedStems = new HashSet<Role> { Role.Pad, Role.Melody },
            ExcludedStingers = Enum.GetValues<StingerKind>().Where(k => k is not (StingerKind.Victory or StingerKind.Danger)).ToHashSet(),
        };
        GamePack.Export(Song, _folder, AudioFormat.Wav, bpm: 240, states: states, contents: contents);
        var actual = Directory.GetFiles(_folder, "*.wav", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);

        var sizes = PackSizes.Estimate(Song, AudioFormat.Wav, 240);
        var estimate = sizes.Total(contents, states);
        Assert.InRange(estimate, actual * 0.97, actual * 1.03);
        Assert.True(sizes.Total(PackContents.All, states) > estimate);
        Assert.True(sizes.Total(MainThemeOnly(states), states) < sizes.Total(contents, states));
        Assert.True(PackSizes.Estimate(Song, AudioFormat.Ogg, 240).Total(PackContents.All, states) < sizes.Total(PackContents.All, states) / 5);
    }

    [Fact]
    public void ArgumentsAreChecked()
    {
        Assert.Throws<ArgumentNullException>(() => PackSizes.Estimate(null!));
        var sizes = PackSizes.Estimate(Song);
        Assert.Throws<ArgumentNullException>(() => sizes.Total(null!, AllStates));
        Assert.Throws<ArgumentNullException>(() => sizes.Total(PackContents.All, null!));
    }
}

// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Editor.Tests;

public sealed class EditorSettingsDetailTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    [Fact]
    public void TheDefaultsAreNormalSizeWithTooltipsAndTheUsualFolders()
    {
        var settings = new EditorSettings();
        Assert.Equal((1f, true), (settings.Scale, settings.Tooltips));
        Assert.All([settings.ProjectFolder, settings.SoundtrackFolder, settings.PackFolder, settings.MidiFolder,
            settings.AutosaveFolder], Assert.Null);
        Assert.Equal([1f, 1.25f, 1.5f, 2f], EditorSettings.Scales);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void EachOfTheOfferedScalesIsKept(float scale)
    {
        new EditorSettings(scale).Save(At("s.json"));
        Assert.Equal(scale, EditorSettings.Load(At("s.json")).Scale);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1.3")]
    [InlineData("-2")]
    [InlineData("40")]
    public void ANoOfferedScaleBecomesNormalSize(string scale)
    {
        File.WriteAllText(At("s.json"), $"{{\"Scale\":{scale}}}");
        Assert.Equal(1f, EditorSettings.Load(At("s.json")).Scale);
    }

    [Fact]
    public void EveryFolderAndTheTooltipChoiceSurviveARestart()
    {
        var chosen = new EditorSettings(2, "/p", false, "/s", "/k", "/m", "/a");
        chosen.Save(At("s.json"));
        var loaded = EditorSettings.Load(At("s.json"));
        Assert.Equal(chosen, loaded);
        Assert.Equal(("/p", "/s", "/k", "/m", "/a", false), (loaded.ProjectFolder, loaded.SoundtrackFolder,
            loaded.PackFolder, loaded.MidiFolder, loaded.AutosaveFolder, loaded.Tooltips));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[1,2]")]
    [InlineData("{\"Scale\":\"big\"}")]
    [InlineData("{\"Scale\":")]
    public void UnusableFilesGiveTheDefaults(string text)
    {
        File.WriteAllText(At("s.json"), text);
        Assert.Equal(new EditorSettings(), EditorSettings.Load(At("s.json")));
    }

    [Fact]
    public void AMissingFileGivesTheDefaults() =>
        Assert.Equal(new EditorSettings(), EditorSettings.Load(At("nope.json")));

    [Fact]
    public void SaveMakesTheFolderItNeeds()
    {
        var path = At(Path.Combine("deep", "er", "s.json"));
        new EditorSettings(1.5f).Save(path);
        Assert.Equal(1.5f, EditorSettings.Load(path).Scale);
    }

    [Fact]
    public void SaveToAnImpossiblePlaceIsQuietlyGivenUp()
    {
        File.WriteAllText(At("file"), "x");
        new EditorSettings(2).Save(At(Path.Combine("file", "s.json"))); // a file where a folder should be
        Assert.False(File.Exists(At(Path.Combine("file", "s.json"))));
    }
}

public sealed class EditorConfigDetailTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    private EditorConfig Read(string json, out string? problem)
    {
        File.WriteAllText(At("editor.json"), json);
        return EditorConfig.Load(At("editor.json"), out problem);
    }

    [Fact]
    public void TheBuiltInValuesAreTheDocumentedOnes()
    {
        var config = new EditorConfig();
        Assert.Equal(("projects", "soundtracks", "sndtrk", "midi", "autosave"),
            (config.Folders.Projects, config.Folders.Soundtracks, config.Folders.Packs, config.Folders.Midi, config.Folders.Autosave));
        Assert.Equal((1100, 820, 1080), (config.Window.Width, config.Window.Height, config.Window.ContentWidth));
        Assert.Equal(17f, config.Font.Size);
        Assert.Equal((140, 200, 5), (config.Audio.OutputLatencyMs, config.Audio.FallbackLatencyMs, config.Audio.AutosaveSeconds));
        Assert.Equal((1, "Adventure", "Chiptune"), (config.NewProject.Seed, config.NewProject.Genre, config.NewProject.Style));
        Assert.Equal("editor.json", EditorConfig.FileName);
    }

    [Fact]
    public void EveryPartHasAColourAndTheyAreAllDifferent()
    {
        var config = new EditorConfig();
        var colours = Enum.GetValues<Role>().Select(config.Color).ToList();
        Assert.Equal(colours.Count, colours.Distinct().Count());
        Assert.All(colours, c => Assert.Equal(1f, c.W));
        Assert.Equal(new Vector4(0xF2 / 255f, 0x4D / 255f, 0x4D / 255f, 1), config.Color(Role.Drums));
    }

    [Theory]
    [InlineData("F24D4D")] // no hash
    [InlineData("#F24D4")] // too short
    [InlineData("#F24D4D0")] // too long
    [InlineData("#GGGGGG")]
    [InlineData("#-12345")]
    [InlineData("")]
    public void AColourThatCannotBeReadFallsBackToTheBuiltInOneWhenLoaded(string bad)
    {
        var config = Read($"{{\"partColors\":{{\"bass\":\"{bad}\"}}}}", out var problem);
        Assert.Null(problem);
        Assert.Equal(new EditorConfig().Color(Role.Bass), config.Color(Role.Bass));
    }

    [Fact]
    public void AColourForNoKnownPartIsWhiteWhenAskedDirectly()
    {
        var config = new EditorConfig { PartColors = new() { ["drums"] = "nonsense" } };
        Assert.Equal(Vector4.One, config.Color(Role.Drums));
        Assert.Equal(Vector4.One, config.Color(Role.Melody)); // not in the table at all
    }

    [Fact]
    public void ColoursAreReadInAnyCaseOfHexDigits()
    {
        var config = Read("{\"partColors\":{\"melody\":\"#00ff80\"}}", out _);
        Assert.Equal(new Vector4(0, 1, 128 / 255f, 1), config.Color(Role.Melody));
    }

    [Fact]
    public void CommentsTrailingCommasAndAnyCaseOfNamesAreAllowed()
    {
        var config = Read("""
            {
              // how big the window is
              "WINDOW": { "width": 1500, "Height": 900, },
              /* the type */
              "font": { "size": 20 },
            }
            """, out var problem);
        Assert.Null(problem);
        Assert.Equal((1500, 900, 20f), (config.Window.Width, config.Window.Height, config.Font.Size));
    }

    [Fact]
    public void AFileHoldingJustSomeValuesKeepsTheRestAtTheirDefaults()
    {
        var config = Read("{\"audio\":{\"autosaveSeconds\":30}}", out _);
        Assert.Equal(30, config.Audio.AutosaveSeconds);
        Assert.Equal(140, config.Audio.OutputLatencyMs);
        Assert.Equal(1100, config.Window.Width);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{\"folders\":null,\"window\":null,\"font\":null,\"audio\":null,\"newProject\":null}")]
    public void MissingOrNullSectionsGiveTheBuiltInOnes(string json)
    {
        var config = Read(json, out _);
        Assert.Equal(new EditorConfig().Window.Width, config.Window.Width);
        Assert.Equal("projects", config.Folders.Projects);
        Assert.Equal("Adventure", config.NewProject.Genre);
    }

    [Fact]
    public void NumbersOutOfRangeAreBroughtIntoRange()
    {
        var low = Read("{\"window\":{\"width\":1,\"height\":1,\"contentWidth\":1},\"font\":{\"size\":1},\"audio\":{\"outputLatencyMs\":-5,\"fallbackLatencyMs\":-5,\"autosaveSeconds\":0},\"newProject\":{\"seed\":-4}}", out _);
        Assert.Equal((400, 300, 600), (low.Window.Width, low.Window.Height, low.Window.ContentWidth));
        Assert.Equal(8f, low.Font.Size);
        Assert.Equal((0, 0, 1), (low.Audio.OutputLatencyMs, low.Audio.FallbackLatencyMs, low.Audio.AutosaveSeconds));
        Assert.Equal(0, low.NewProject.Seed);

        var high = Read("{\"window\":{\"width\":99999,\"height\":99999,\"contentWidth\":99999},\"font\":{\"size\":999},\"audio\":{\"outputLatencyMs\":99999,\"fallbackLatencyMs\":99999,\"autosaveSeconds\":99999}}", out _);
        Assert.Equal((8000, 6000, 4000), (high.Window.Width, high.Window.Height, high.Window.ContentWidth));
        Assert.Equal(48f, high.Font.Size);
        Assert.Equal((2000, 2000, 3600), (high.Audio.OutputLatencyMs, high.Audio.FallbackLatencyMs, high.Audio.AutosaveSeconds));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData("config")]
    [InlineData("CONFIG")]
    [InlineData(" Config ")]
    public void AFolderNameThatIsNotOnePlainNameIsReplaced(string name)
    {
        var config = Read($"{{\"folders\":{{\"projects\":\"{name}\",\"midi\":\"{name}\"}}}}", out _);
        Assert.Equal("projects", config.Folders.Projects);
        Assert.Equal("midi", config.Folders.Midi);
    }

    [Fact]
    public void APlainFolderNameIsKeptAndTrimmed()
    {
        var config = Read("{\"folders\":{\"projects\":\" My Songs \",\"packs\":\"out\"}}", out _);
        Assert.Equal("My Songs", config.Folders.Projects);
        Assert.Equal("out", config.Folders.Packs);
    }

    [Fact]
    public void AnUnknownGenreOrStyleBecomesTheDefault()
    {
        var config = Read("{\"newProject\":{\"genre\":\"Polka\",\"style\":\"Loud\",\"seed\":9}}", out _);
        Assert.Equal(("Adventure", "Chiptune", 9), (config.NewProject.Genre, config.NewProject.Style, config.NewProject.Seed));
        var known = Read("{\"newProject\":{\"genre\":\"Rock\",\"style\":\"Electronic\"}}", out _);
        Assert.Equal(("Rock", "Electronic"), (known.NewProject.Genre, known.NewProject.Style));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"window\":")]
    [InlineData("{\"window\":{\"width\":\"wide\"}}")]
    public void AFileThatCannotBeReadGivesTheDefaultsAndExplainsWhy(string json)
    {
        var config = Read(json, out var problem);
        Assert.NotNull(problem);
        Assert.Contains("editor.json", problem);
        Assert.Equal(1100, config.Window.Width);
    }

    [Fact]
    public void AMissingFileIsNotAProblem()
    {
        var config = EditorConfig.Load(At("none.json"), out var problem);
        Assert.Null(problem);
        Assert.Equal(1100, config.Window.Width);
    }

    [Fact]
    public void EnsureFileWritesTheDefaultsOnceAndNeverOverwrites()
    {
        var path = At(Path.Combine("config", "editor.json"));
        EditorConfig.EnsureFile(path);
        Assert.True(File.Exists(path));
        Assert.Contains("\n", File.ReadAllText(path)); // indented
        Assert.Equal(new EditorConfig().Window.Width, EditorConfig.Load(path, out var problem).Window.Width);
        Assert.Null(problem);

        File.WriteAllText(path, "{\"font\":{\"size\":30}}");
        EditorConfig.EnsureFile(path);
        Assert.Equal("{\"font\":{\"size\":30}}", File.ReadAllText(path));
    }

    [Fact]
    public void EnsureFileToAnImpossiblePlaceIsQuietlyGivenUp()
    {
        File.WriteAllText(At("blocker"), "x");
        EditorConfig.EnsureFile(At(Path.Combine("blocker", "editor.json")));
        Assert.False(Directory.Exists(At("blocker")));
    }

    [Fact]
    public void ALoadedConfigIsAlwaysCompleteEvenIfTheFileOmittedEveryPartColour()
    {
        var config = Read("{\"partColors\":{}}", out _);
        Assert.Equal(5, config.PartColors.Count);
        Assert.All(Enum.GetValues<Role>(), role => Assert.NotEqual(Vector4.One, config.Color(role)));
    }
}

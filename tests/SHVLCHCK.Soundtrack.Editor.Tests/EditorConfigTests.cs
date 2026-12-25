// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Editor.Tests;

public sealed class EditorConfigTests : IDisposable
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
    public void AFolderThatCannotBeWrittenToIsReportedAndOneThatCanIsNot()
    {
        Assert.Null(EditorGame.WriteProblem(_folder));
        var problem = EditorGame.WriteProblem(Path.Combine(_folder, "missing", "deeper"));
        Assert.NotNull(problem);
        Assert.Contains("cannot be written to", problem);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public void ANullColourListIsReplacedByTheBuiltInColours()
    {
        var config = Read("""{ "partColors": null }""", out var problem);
        Assert.Null(problem);
        Assert.Equal(new EditorConfig().PartColors, config.PartColors);
        Assert.Equal(new EditorConfig().Color(Role.Bass), config.Color(Role.Bass));
    }

    [Theory]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, true, true)]
    [InlineData(false, false, false, false)]
    [InlineData(true, false, true, false)]   // AltGr on Windows is Control plus the right Alt: not the shortcut key there
    public void AltGrIsNotTheShortcutKeyOnWindows(bool left, bool right, bool rightAlt, bool expected)
    {
        if (!OperatingSystem.IsWindows() && left && rightAlt) expected = true;
        Assert.Equal(expected, EditorGame.ControlHeld(left, right, rightAlt));
    }
    [Fact]
    public void WithoutAFileTheBuiltInValuesApplyAndTheFileCanBeWritten()
    {
        var config = EditorConfig.Load(At("editor.json"), out var problem);
        Assert.Null(problem);
        Assert.Equal(("Project", "soundtracks", "sndtrk", "midi", "autosave"),
            (config.Folders.Projects, config.Folders.Soundtracks, config.Folders.Packs, config.Folders.Midi,
                config.Folders.Autosave));
        Assert.Equal((1100, 820, 1080), (config.Window.Width, config.Window.Height, config.Window.ContentWidth));
        Assert.False(File.Exists(At("editor.json")));

        EditorConfig.EnsureFile(At("editor.json"));
        Assert.True(File.Exists(At("editor.json")));
        var again = EditorConfig.Load(At("editor.json"), out problem);
        Assert.Null(problem);
        Assert.Equal(config.PartColors, again.PartColors);
    }

    [Fact]
    public void AnEditedFileIsNotOverwritten()
    {
        File.WriteAllText(At("editor.json"), """{ "folders": { "packs": "packs" } }""");
        EditorConfig.EnsureFile(At("editor.json"));
        Assert.Equal("packs", EditorConfig.Load(At("editor.json"), out _).Folders.Packs);
    }

    [Fact]
    public void ValuesCanBeChangedAndPartsHaveTheirColors()
    {
        var config = Read("""
            {
              "folders": { "projects": "songs" },
              "window": { "contentWidth": 1200 },
              "partColors": { "drums": "#00FF00" },
              "newProject": { "seed": 7, "genre": "Rock", "style": "Electronic" }
            }
            """, out var problem);
        Assert.Null(problem);
        Assert.Equal("songs", config.Folders.Projects);
        Assert.Equal(1200, config.Window.ContentWidth);
        Assert.Equal(new Vector4(0, 1, 0, 1), config.Color(Role.Drums));
        Assert.Equal((7, "Rock", "Electronic"), (config.NewProject.Seed, config.NewProject.Genre, config.NewProject.Style));
        // Parts left out keep their usual colors, and nothing is white but the master.
        Assert.All(Enum.GetValues<Role>(), role => Assert.NotEqual(Vector4.One, config.Color(role)));

        var model = new EditorModel(At("p"), At("p"), config);
        Assert.Equal((7ul, "Rock"), (model.Project.Song.Seed, model.Project.Song.Genre));
        Assert.Equal("Electronic", model.Project.Style);
    }

    [Fact]
    public void ValuesThatMakeNoSenseAreReplaced()
    {
        var config = Read("""
            {
              "folders": { "projects": "../elsewhere", "soundtracks": "", "packs": "config", "midi": "a/b", "autosave": "config" },
              "window": { "width": 5, "height": 99999, "contentWidth": 10 },
              "font": { "size": 400 },
              "audio": { "outputLatencyMs": -5, "autosaveSeconds": 0 },
              "partColors": { "bass": "yellow", "melody": "#12345" },
              "newProject": { "seed": -3, "genre": "Polka", "style": "Wax" }
            }
            """, out var problem);
        Assert.Null(problem);
        Assert.Equal(("Project", "soundtracks", "sndtrk", "midi", "autosave"),
            (config.Folders.Projects, config.Folders.Soundtracks, config.Folders.Packs, config.Folders.Midi,
                config.Folders.Autosave));
        Assert.Equal((400, 6000, 600), (config.Window.Width, config.Window.Height, config.Window.ContentWidth));
        Assert.Equal(48, config.Font.Size);
        Assert.Equal((0, 1), (config.Audio.OutputLatencyMs, config.Audio.AutosaveSeconds));
        Assert.Equal(new EditorConfig().PartColors["bass"], config.PartColors["bass"]);
        Assert.Equal(new EditorConfig().PartColors["melody"], config.PartColors["melody"]);
        Assert.Equal((0, "Adventure", "Chiptune"), (config.NewProject.Seed, config.NewProject.Genre, config.NewProject.Style));
    }

    [Fact]
    public void ADamagedFileFallsBackAndIsLeftForRepair()
    {
        var config = Read("{ not json", out var problem);
        Assert.NotNull(problem);
        Assert.Contains("editor.json", problem);
        Assert.Equal("Project", config.Folders.Projects);
        Assert.Equal("{ not json", File.ReadAllText(At("editor.json")));
        EditorConfig.EnsureFile(At("editor.json"));
        Assert.Equal("{ not json", File.ReadAllText(At("editor.json")));
    }
}

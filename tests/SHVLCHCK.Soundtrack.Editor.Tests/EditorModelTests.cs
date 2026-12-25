// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor.Tests;

public sealed class EditorModelTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private EditorModel Model() => new(Path.Combine(_folder, "projects"), Path.Combine(_folder, "autosave"));

    private bool HasAutosave => File.Exists(Path.Combine(_folder, "autosave", "autosave" + ProjectFile.Extension));

    [Fact]
    public void UndoBringsBackTheEarlierSong()
    {
        var model = Model();
        model.Generate(8);
        model.SetTempo(90);
        model.SetTempo(91);
        model.Undo();
        Assert.Equal((8UL, false), (model.Project.Song.Seed, model.Project.Tempo == 91));
        model.Undo();
        Assert.Equal(1UL, model.Project.Song.Seed);
        model.Redo();
        Assert.Equal(8UL, model.Project.Song.Seed);
    }

    [Fact]
    public void SaveThenOpenRestoresTheProject()
    {
        var model = Model();
        model.Generate(8);
        model.SetOctave(1);
        model.Save("boss");
        Assert.False(model.Dirty);
        Assert.Equal(["boss"], model.ProjectNames());

        var other = Model();
        other.Open("boss");
        Assert.Equal((8UL, 1), (other.Project.Song.Seed, other.Project.Octave));
        Assert.False(other.Dirty);
    }

    [Fact]
    public void UnsavedWorkIsOfferedBackAfterACrash()
    {
        var crashed = Model();
        crashed.Generate(8);
        crashed.Update(TimeSpan.FromSeconds(6)); // no clean exit after this
        Assert.True(HasAutosave);

        var next = Model();
        Assert.True(next.CanRecover);
        next.Generate(9);
        next.Update(TimeSpan.FromSeconds(6)); // must not overwrite what has not been recovered yet
        next.Recover();
        Assert.Equal(8UL, next.Project.Song.Seed);
        Assert.True(next.Dirty);
    }

    [Fact]
    public void TheRecoveryCopyGoesWhereTheAutosaveFolderIsSet()
    {
        var model = Model();
        var elsewhere = Path.Combine(_folder, "elsewhere", "deeper");
        model.AutosaveFolder = elsewhere;
        model.Generate(8);
        model.Autosave();
        Assert.True(File.Exists(Path.Combine(elsewhere, "autosave" + ProjectFile.Extension)));
        Assert.False(HasAutosave);
    }

    [Fact]
    public void SavingRemovesTheRecoveryCopy()
    {
        var model = Model();
        model.Generate(8);
        model.Autosave();
        model.Save("kept");
        Assert.False(HasAutosave);
        Assert.False(Model().CanRecover);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a/b")]
    public void BadFileNamesAreReportedNotThrown(string name)
    {
        var model = Model();
        model.Save(name);
        Assert.StartsWith("Save failed", model.Message);
    }

    [Fact]
    public void SaveToAndOpenFromUseTheFileTheUserChose()
    {
        var model = Model();
        model.Generate(9);
        var path = Path.Combine(_folder, "elsewhere", "chosen.shvlproj");
        model.SaveTo(path);
        Assert.True(File.Exists(path));
        Assert.False(model.Dirty);
        Assert.Empty(model.ProjectNames());

        var other = Model();
        other.OpenFrom(path);
        Assert.Equal(9UL, other.Project.Song.Seed);
    }

    [Fact]
    public void OpeningAMissingProjectLeavesTheCurrentOne()
    {
        var model = Model();
        model.Open("nothing");
        Assert.StartsWith("Open failed", model.Message);
        Assert.Equal(1UL, model.Project.Song.Seed);
    }
}

public class EditorProjectFolderTests
{
    [Fact]
    public void ExportsFollowTheFolderOfTheProjectLastSavedUnlessSet()
    {
        var root = Directory.CreateTempSubdirectory("shvlchck").FullName;
        var model = new EditorModel(root, root);
        Assert.Equal(root, model.WavFolder);

        var folder = Path.Combine(root, "theme");
        Directory.CreateDirectory(folder);
        model.SaveTo(Path.Combine(folder, "theme" + ProjectFile.Extension));
        Assert.Equal((folder, folder, folder), (model.WavFolder, model.PackFolder, model.MidiFolder));

        model.PackFolder = Path.Combine(root, "packs");
        Assert.Equal((folder, Path.Combine(root, "packs")), (model.WavFolder, model.PackFolder));
        model.ClearExportFolders();
        Assert.Equal(folder, model.PackFolder);
        Directory.Delete(root, recursive: true);
    }
}

public class EditorSoundTests
{
    [Fact]
    public void GenreStyleAndMixerChangesCanBeUndone()
    {
        var folder = Directory.CreateTempSubdirectory("shvlchck").FullName;
        var model = new EditorModel(folder, folder);

        model.SetGenre("Rock");
        model.SetStyle("Electronic");
        model.SetMix(model.Project.Mix with { RoomSize = 0.9f });
        Assert.Equal(("Rock", "Electronic", 0.9f, 1UL),
            (model.Project.Song.Genre, model.Project.Style, model.Project.Mix.RoomSize, model.Project.Song.Seed));

        model.Undo();
        model.Undo();
        model.Undo();
        Assert.Equal(("Adventure", "Chiptune"), (model.Project.Song.Genre, model.Project.Style));

        model.SetSoundFont(Path.Combine(folder, "missing.sf2"));
        Assert.StartsWith("Load SoundFont failed", model.Message);
        Assert.Null(model.Project.SoundFont);
        Directory.Delete(folder, recursive: true);
    }
}

public class EditorShapingTests
{
    private static EditorModel Model() => new(
        Path.Combine(Path.GetTempPath(), "shvlchck-unused"), Path.Combine(Path.GetTempPath(), "shvlchck-unused"));

    [Fact]
    public void MoodAndRemixDoNotTouchTheStoredNotesUntilKept()
    {
        var model = Model();
        var written = model.Project.Song;
        model.SetMood(new Mood(Energy: 1));
        model.ToggleRemix(Remix.Simple);
        model.ToggleRemix(Remix.Complex);
        Assert.Equal(Remix.Complex, model.Project.Remix);
        Assert.Same(written, model.Project.Song);
        Assert.False(model.CanEditNotes);
        Assert.True(model.PlayingTempo > model.Project.Tempo);

        model.KeepArrangement();
        Assert.True(model.CanEditNotes);
        Assert.NotSame(written, model.Project.Song);
    }

    [Fact]
    public void ClickingAddsThenRemovesANoteAndUndoRestoresIt()
    {
        var model = Model();
        var before = model.Project.Song.A[Role.Melody].Notes.Count;
        model.ToggleNote(SectionKind.A, Role.Melody, 0, 100);
        Assert.Equal(before + 1, model.Project.Song.A[Role.Melody].Notes.Count);
        model.ToggleNote(SectionKind.A, Role.Melody, 10, 100);
        Assert.Equal(before, model.Project.Song.A[Role.Melody].Notes.Count);
        model.Undo();
        Assert.Equal(before + 1, model.Project.Song.A[Role.Melody].Notes.Count);
    }

    [Fact]
    public async Task TheWholeSongWaveformIsBuiltInTheBackgroundOnlyWhilePlaying()
    {
        var model = Model();
        Assert.Null(model.SongWaveform(playing: false));
        Assert.Null(model.SongWaveform(playing: true)); // started, not ready yet

        Waveform? wave = null;
        for (var i = 0; i < 600 && wave is null; i++)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
            wave = model.SongWaveform(playing: true);
        }

        Assert.NotNull(wave);
        Assert.True(wave.Frames > 0);
        Assert.False(model.WaveformIsStale);
    }

    [Fact]
    public void TheWaveformCoversTheIntroAndTheLoop()
    {
        var wave = Model().Waveform();
        Assert.Equal(1000, wave.Peaks.Length);
        Assert.InRange(wave.LoopStart, 0.05f, 0.07f); // two bars of thirty-four
        Assert.Contains(wave.Peaks, p => p > 0.05f);
    }
}

public sealed class EditorFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private EditorModel Model() => new(_folder, Path.Combine(_folder, "autosave"));

    [Fact]
    public async Task APackAndABatchAreExportedInTheBackground()
    {
        var model = Model();
        model.Save("one");
        File.WriteAllText(Path.Combine(_folder, "broken.shvlproj"), "nonsense");

        model.ExportAllPacks();
        await model.Job!;
        model.Update(TimeSpan.Zero);

        Assert.Null(model.Job);
        Assert.StartsWith("Exported 1 of 2 projects", model.Message);
        Assert.True(File.Exists(Path.Combine(_folder, "one" + PackManifest.ArchiveExtension)));
    }

    [Fact]
    public async Task ImportingMidiCanBeUndoneAndVaried()
    {
        var model = Model();
        model.Generate(8);
        model.ExportMidi();
        await model.Job!;
        model.Update(TimeSpan.Zero);
        var file = Directory.GetFiles(_folder, "*.mid").Single();
        model.Generate(9);
        model.ImportMidi(file);
        Assert.StartsWith("Imported", model.Message);

        model.Vary(5);
        foreach (var kind in Enum.GetValues<SectionKind>())
            foreach (var track in model.Project.Song[kind].Tracks)
                Assert.All(track.Notes, n => Assert.True(n.Start < model.Project.Song[kind].LengthTicks));
        model.Undo();
        model.Undo();
        Assert.Equal(9UL, model.Project.Song.Seed);
    }
}

public sealed class EditorSettingsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void SettingsSurviveARestartAndBadFilesGiveDefaults()
    {
        var path = Path.Combine(_folder, "settings.json");
        Assert.Equal(new EditorSettings(), EditorSettings.Load(path));
        var chosen = new EditorSettings(1.5f, "/somewhere/projects", false, PackFolder: "/somewhere/packs");
        chosen.Save(path);
        Assert.Equal(chosen, EditorSettings.Load(path));
        Assert.Equal("/somewhere/packs", EditorSettings.Load(path).PackFolder);
        File.WriteAllText(path, "{\"Scale\":40}");
        Assert.Equal(1, EditorSettings.Load(path).Scale);
        File.WriteAllText(path, "nonsense");
        Assert.Equal(new EditorSettings(), EditorSettings.Load(path));
    }

    [Fact]
    public void SavingSettingsLeavesNoTemporaryFileAndReplacesTheOldOne()
    {
        var path = Path.Combine(_folder, "settings.json");
        new EditorSettings(1.5f).Save(path);
        new EditorSettings(2f).Save(path);
        Assert.Equal(2f, EditorSettings.Load(path).Scale);
        Assert.Equal([path], Directory.GetFiles(_folder));
    }

    [Fact]
    public void ATemplateBringsItsMood()
    {
        var model = new EditorModel(_folder, _folder);
        var boss = SHVLCHCK.Soundtrack.Core.Catalog.Presets.Single(p => p.Name == "Boss fight");
        model.UsePreset(boss);
        Assert.Equal((boss.Mood, boss.Genre), (model.Project.Mood, model.Project.Song.Genre));
        Assert.True(model.PlayingTempo > model.Project.Tempo);
    }
}

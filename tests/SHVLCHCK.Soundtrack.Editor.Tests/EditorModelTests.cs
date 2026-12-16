namespace SHVLCHCK.Soundtrack.Editor.Tests;

public sealed class EditorModelTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private EditorModel Model() => new(Path.Combine(_folder, "projects"), Path.Combine(_folder, "autosave"));

    private bool HasAutosave => File.Exists(Path.Combine(_folder, "autosave", "autosave.shvlproj"));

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
    public void OpeningAMissingProjectLeavesTheCurrentOne()
    {
        var model = Model();
        model.Open("nothing");
        Assert.StartsWith("Open failed", model.Message);
        Assert.Equal(1UL, model.Project.Song.Seed);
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

// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.IO.Compression;

namespace SHVLCHCK.Soundtrack.Core.Tests;

public sealed class StingerAndProjectTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Path_(string name) => System.IO.Path.Combine(_folder, name + ProjectFile.Extension);

    [Fact]
    public void StingersStayInKeyAndInsideTheirBars()
    {
        foreach (var kind in Enum.GetValues<StingerKind>())
            foreach (var mode in Enum.GetValues<Mode>())
                for (var tonic = 0; tonic < 12; tonic++)
                    for (var chord = 0; chord < 7; chord++)
                    {
                        var stinger = Stingers.Write(kind, tonic, mode, chord);
                        foreach (var track in stinger.Tracks)
                            foreach (var note in track.Notes)
                            {
                                Assert.InRange(note.Start + note.Length, 1, stinger.LengthTicks);
                                if (track.Role != Role.Drums) Assert.True(Music.InScale(note.Pitch, tonic, mode));
                            }
                    }
    }

    [Fact]
    public void EveryStingerHasItsOwnShapeAndLength()
    {
        var kinds = Enum.GetValues<StingerKind>();
        Assert.Equal(13, kinds.Length);

        var melodies = new HashSet<string>();
        foreach (var kind in kinds)
        {
            var stinger = Stingers.Write(kind, 0, Mode.Major, 0);
            Assert.Equal(Stingers.Bars(kind), stinger.Bars);
            Assert.Equal(kind.ToString(), stinger.Name);
            Assert.NotEmpty(stinger[Role.Melody].Notes);
            Assert.True(melodies.Add(string.Join(',', stinger[Role.Melody].Notes.Select(n => $"{n.Start}:{n.Pitch}"))), kind.ToString());
        }
        Assert.True(Stingers.Bars(StingerKind.PlayerDeath) < Stingers.Bars(StingerKind.GameOver));
    }

    [Fact]
    public void ProjectRoundTripsWithItsNotes()
    {
        var project = Project.FromSeed(12) with { Tempo = 90, Octave = -1 };
        ProjectFile.Save(Path_("a"), project);
        var loaded = ProjectFile.Load(Path_("a"));

        Assert.Equal((12UL, 90, -1), (loaded.Song.Seed, loaded.Tempo, loaded.Octave));
        foreach (var kind in Enum.GetValues<SectionKind>())
        {
            Assert.Equal(project.Song[kind].Chords, loaded.Song[kind].Chords);
            Assert.Equal(
                project.Song[kind].Tracks.SelectMany(t => t.Notes),
                loaded.Song[kind].Tracks.SelectMany(t => t.Notes));
        }
        Assert.False(File.Exists(Path_("a") + ".tmp"));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("{\"schemaVersion\":99}")]
    [InlineData("{\"schemaVersion\":1,\"project\":{\"tempo\":90}}")]
    [InlineData("{\"schemaVersion\":\"one\"}")]
    public void UnreadableProjectsAreReportedAsInvalidData(string json)
    {
        using (var zip = ZipFile.Open(Path_("bad"), ZipArchiveMode.Create))
        using (var writer = new StreamWriter(zip.CreateEntry("project.json").Open()))
            writer.Write(json);
        Assert.Throws<InvalidDataException>(() => ProjectFile.Load(Path_("bad")));
    }

    [Fact]
    public void UndoAndRedoWalkTheHistory()
    {
        var history = new History<int>(0);
        history.Apply(1, "generate");
        history.Apply(2, "tempo", merge: true);
        history.Apply(3, "tempo", merge: true);
        Assert.Equal("tempo", history.UndoLabel);

        Assert.True(history.Undo());
        Assert.Equal(1, history.Present); // the whole drag is one step
        Assert.Equal("tempo", history.RedoLabel);
        Assert.True(history.Undo());
        Assert.False(history.Undo());
        Assert.Equal(0, history.Present);

        Assert.True(history.Redo());
        Assert.True(history.Redo());
        Assert.False(history.Redo());
        Assert.Equal(3, history.Present);

        history.Undo();
        history.Apply(7, "tempo", merge: true); // after undoing, a change is a new step
        Assert.Null(history.RedoLabel);
        history.Undo();
        Assert.Equal(1, history.Present);
    }
}

public class CatalogTests
{
    [Fact]
    public void EveryGenreComposesInKeyAndInsideItsSections()
    {
        foreach (var genre in Catalog.Genres)
            for (ulong seed = 0; seed < 200; seed++)
            {
                var song = Composer.Compose(seed, genre);
                Assert.Equal(genre.Name, song.Genre);
                foreach (var kind in Enum.GetValues<SectionKind>())
                    foreach (var track in song[kind].Tracks)
                        foreach (var note in track.Notes)
                        {
                            Assert.InRange(note.Start + note.Length, 1, song[kind].LengthTicks);
                            if (track.Role is not (Role.Drums or Role.Percussion))
                                Assert.True(Music.InScale(note.Pitch, song.Tonic, song.Mode));
                        }
            }
    }

    [Fact]
    public void PresetsNameThingsThatExist()
    {
        Assert.All(Catalog.Presets, p =>
        {
            Catalog.FindGenre(p.Genre);
            Catalog.FindStyle(p.Style);
        });
        Assert.Throws<InvalidDataException>(() => Genre.Parse("{}"));
    }
}

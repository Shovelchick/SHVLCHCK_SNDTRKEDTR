// SHVLCHCK_SNDTRKEDTR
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
                      for (var version = 0; version < Stingers.Versions; version++)
                    {
                        var stinger = Stingers.Write(kind, tonic, mode, chord, version: version);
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
        Assert.Equal(15, kinds.Length);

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
    public void EveryStingerHasThreeDifferentVersionsAndTheFirstIsTheOriginalTune()
    {
        Assert.Equal(3, Stingers.Versions);
        var tunes = new HashSet<string>();
        foreach (var kind in Enum.GetValues<StingerKind>())
        {
            Assert.Equal(Stingers.Versions, Stingers.VersionsOf(kind));
            Assert.Same(Stingers.Defaults[kind], Stingers.Definition(kind, version: 0));
            for (var version = 0; version < Stingers.Versions; version++)
            {
                var definition = Stingers.Definition(kind, version: version);
                Assert.Equal(definition.Bars, Stingers.Bars(kind, version: version));
                var melody = Stingers.Write(kind, 0, Mode.Major, 0, version: version)[Role.Melody].Notes;
                Assert.NotEmpty(melody);
                Assert.True(tunes.Add(string.Join(',', melody.Select(n => $"{n.Start}:{n.Length}:{n.Pitch}"))), $"{kind} version {version + 1}");
            }
        }
        Assert.Equal(Enum.GetValues<StingerKind>().Length * Stingers.Versions, tunes.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => Stingers.Definition(StingerKind.Victory, version: Stingers.Versions));
        Assert.Throws<ArgumentOutOfRangeException>(() => Stingers.Definition(StingerKind.Victory, version: -1));
    }

    [Fact]
    public void ACueHoldsItsOwnVersionsAndAFileKeepsAllThree()
    {
        var definitions = Stingers.Defaults.ToDictionary();
        var changed = definitions[StingerKind.Victory];
        definitions[StingerKind.Victory] = changed with { Bars = changed.Bars + 1 };

        // Changing the first version leaves the saved alternates alone, and a cue without any has one version.
        Assert.Equal(Stingers.Versions, Stingers.VersionsOf(StingerKind.Victory, definitions));
        Assert.Equal(changed.Bars + 1, Stingers.Bars(StingerKind.Victory, definitions));
        Assert.Equal(changed.Alternates![0].Bars, Stingers.Bars(StingerKind.Victory, definitions, 1));
        definitions[StingerKind.Victory] = changed with { Alternates = [] };
        Assert.Equal(1, Stingers.VersionsOf(StingerKind.Victory, definitions));
        Assert.Equal(changed.Bars, Stingers.Bars(StingerKind.Victory, definitions, 2));

        // The versions are written to the file, so a later change to the built-in tunes cannot alter the song.
        var path = Path_("versions");
        ProjectFile.Save(path, Project.FromSeed(3));
        var root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        var victory = root["project"]!["stingerDefinitions"]!["Victory"]!;
        Assert.Equal(Stingers.Versions - 1, victory["alternates"]!.AsArray().Count);
        victory["alternates"]![1]!["bars"] = 7;
        File.WriteAllText(path, root.ToJsonString());
        var loaded = ProjectFile.Load(path);
        Assert.Equal(7, Stingers.Bars(StingerKind.Victory, loaded.EffectiveStingers, 2));
        Assert.Equal(Stingers.Defaults[StingerKind.Victory].Bars, Stingers.Bars(StingerKind.Victory, loaded.EffectiveStingers, 0));
    }

    [Fact]
    public void ASchema4ProjectGetsTheBuiltInVersionsOnlyForCuesThatAreStillTheOriginal()
    {
        var path = Path_("schema4");
        ProjectFile.Save(path, Project.FromSeed(4));
        var root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        root["schemaVersion"] = 4;
        var cues = root["project"]!["stingerDefinitions"]!.AsObject();
        foreach (var (_, cue) in cues) cue!.AsObject().Remove("alternates");
        cues["Victory"]!["bars"] = cues["Victory"]!["bars"]!.GetValue<int>() + 1;
        File.WriteAllText(path, root.ToJsonString());

        var loaded = ProjectFile.Load(path);
        Assert.Equal(1, Stingers.VersionsOf(StingerKind.Victory, loaded.EffectiveStingers));
        Assert.Equal(Stingers.Versions, Stingers.VersionsOf(StingerKind.LevelUp, loaded.EffectiveStingers));
        Assert.Equal(Stingers.Defaults[StingerKind.LevelUp].Alternates![1].Bars, Stingers.Bars(StingerKind.LevelUp, loaded.EffectiveStingers, 2));

        ProjectFile.Save(path, loaded);
        Assert.Equal(ProjectFile.SchemaVersion, System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!["schemaVersion"]!.GetValue<int>());
        Assert.Equal(1, Stingers.VersionsOf(StingerKind.Victory, ProjectFile.Load(path).EffectiveStingers));
    }

    [Fact]
    public void ASchema5CueWithoutItsVersionsIsRejected()
    {
        var path = Path_("missing");
        ProjectFile.Save(path, Project.FromSeed(4));
        var root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        root["project"]!["stingerDefinitions"]!["Victory"]!.AsObject().Remove("alternates");
        File.WriteAllText(path, root.ToJsonString());
        Assert.Contains("alternates", Assert.Throws<InvalidDataException>(() => ProjectFile.Load(path)).Message);
    }

    [Fact]
    public void AProjectSavedWithThirteenCuesGetsTheNewOnesWhenOpened()
    {
        var path = Path_("old");
        ProjectFile.Save(path, Project.FromSeed(5));
        var root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        var cues = root["project"]!["stingerDefinitions"]!.AsObject();
        Assert.True(cues.Remove("Failure"));
        Assert.True(cues.Remove("Reinforcements"));
        File.WriteAllText(path, root.ToJsonString());

        var loaded = ProjectFile.Load(path);
        Assert.Equal(Enum.GetValues<StingerKind>().Length, loaded.EffectiveStingers.Count);
        Assert.Equal(Stingers.Defaults[StingerKind.Failure].Bars, loaded.EffectiveStingers[StingerKind.Failure].Bars);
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

// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.IO.Compression;
using System.Text.Json.Nodes;

namespace SHVLCHCK.Soundtrack.Core.Tests;

public class CatalogDetailTests
{
    [Fact]
    public void TheBuiltInGenresAndStylesAreAllThere()
    {
        Assert.Equal(["Adventure", "Classical", "Rock", "Pop", "Ambient", "Horror", "Synthwave", "Orchestral"], Catalog.Genres.Select(g => g.Name));
        Assert.Equal(["Chiptune", "Electronic", "Realistic", "Soft pads", "Retro synth", "Handheld"], Catalog.Styles.Select(s => s.Name));
    }

    [Fact]
    public void OnlyTheRealisticStyleIsSampled() =>
        Assert.Equal(["Realistic"], Catalog.Styles.Where(s => s.Sampled).Select(s => s.Name));

    [Fact]
    public void FindGenreAndFindStyleReturnTheNamedOne()
    {
        Assert.Same(Catalog.Genres[2], Catalog.FindGenre("Rock"));
        Assert.Same(Catalog.Styles[1], Catalog.FindStyle("Electronic"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("rock")] // names are case sensitive
    [InlineData("Polka")]
    public void UnknownNamesAreInvalidData(string name)
    {
        Assert.Throws<InvalidDataException>(() => Catalog.FindGenre(name));
        Assert.Throws<InvalidDataException>(() => Catalog.FindStyle(name));
    }

    [Fact]
    public void EveryGenreIsUsable()
    {
        foreach (var genre in Catalog.Genres)
        {
            Assert.True(genre.TempoMin > 0 && genre.TempoSteps > 0);
            foreach (var mode in genre.Modes) Assert.True(genre.Progressions[mode].Length >= 2);
            Assert.InRange(genre.BassProgram, 0, 127);
            Assert.InRange(genre.HarmonyProgram, 0, 127);
            Assert.InRange(genre.MelodyProgram, 0, 127);
        }
    }

    [Fact]
    public void EveryStyleHasAMixForEveryPart()
    {
        foreach (var style in Catalog.Styles)
            foreach (var role in Enum.GetValues<Role>())
                Assert.InRange(style.Mix.Level(role), 0f, 2f);
    }

    [Fact]
    public void PresetsHaveDistinctNames() =>
        Assert.Equal(Catalog.Presets.Count, Catalog.Presets.Select(p => p.Name).Distinct().Count());

    [Fact]
    public void ParseRefusesMissingAndEmptyText()
    {
        Assert.Throws<ArgumentNullException>(() => Genre.Parse(null!));
        Assert.Throws<InvalidDataException>(() => Genre.Parse("null"));
        Assert.Throws<InvalidDataException>(() => Genre.Parse("this is not json"));
        Assert.Throws<InvalidDataException>(() => Genre.Parse(""));
    }

    [Fact]
    public void ParseAcceptsABuiltInGenreRewrittenAsJsonAndRejectsAnIncompleteOne()
    {
        var node = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(
            Catalog.Genres[0], new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
            }))!.AsObject();
        Assert.Equal("Adventure", Genre.Parse(node.ToJsonString()).Name);

        node["modes"] = new JsonArray();
        Assert.Throws<InvalidDataException>(() => Genre.Parse(node.ToJsonString()));
    }

    [Theory]
    [InlineData("tempoMin")]
    [InlineData("tempoSteps")]
    public void AGenreWithoutATempoRangeIsIncomplete(string field)
    {
        var node = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(
            Catalog.Genres[0], new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
            }))!.AsObject();
        node[field] = 0;
        Assert.Throws<InvalidDataException>(() => Genre.Parse(node.ToJsonString()));
    }
}

public class ProjectFileDetailTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    [Fact]
    public void FromSeedUsesTheSongsOwnTempoAndTheStylesMix()
    {
        var project = Project.FromSeed(3, "Rock", "Electronic");
        Assert.Equal((3UL, "Rock", "Electronic"), (project.Song.Seed, project.Song.Genre, project.Style));
        Assert.Equal(project.Song.Bpm, project.Tempo);
        Assert.Equal(Catalog.FindStyle("Electronic").Mix, project.Mix);
        Assert.Equal((0, "", null), (project.Octave, project.Name, project.SoundFont));
        Assert.Equal(Remix.None, project.Remix);
    }

    [Fact]
    public void FromSeedWithAnUnknownGenreOrStyleIsInvalidData()
    {
        Assert.Throws<InvalidDataException>(() => Project.FromSeed(1, "Nope"));
        Assert.Throws<InvalidDataException>(() => Project.FromSeed(1, "Adventure", "Nope"));
    }

    [Fact]
    public void EveryProjectFieldSurvivesSaveAndLoad()
    {
        var project = Project.FromSeed(5, "Pop", "Realistic") with
        {
            Tempo = 77, Octave = 2, SoundFont = "/fonts/a.sf2", Mood = new Mood(0.5f, -0.25f, 1),
            Remix = Remix.Simple | Remix.Slower, Locks = new Locks().Toggle(Role.Melody).Toggle(SectionKind.A, 2),
            Name = "N", Description = "D", Author = "A", Version = "V", Notes = "No", Notices = "Nt", Website = "W",
        };
        ProjectFile.Save(At("all"), project);
        var loaded = ProjectFile.Load(At("all"));
        Assert.Equal(project with { Song = loaded.Song, Mix = loaded.Mix, Snapshot = loaded.Snapshot, States = loaded.States, StingerDefinitions = loaded.StingerDefinitions }, loaded);
        foreach (var (kind, definition) in project.EffectiveStingers)
        {
            var saved = loaded.EffectiveStingers[kind];
            Assert.Equal(definition.Bars, saved.Bars);
            Assert.Equal(definition.Notes, saved.Notes);
            Assert.Equal(definition.Drums, saved.Drums);
        }
        Assert.Equal(project.EffectiveStates.Select(s => (s.Name, s.Intensity, s.Cutoff)),
            loaded.EffectiveStates.Select(s => (s.Name, s.Intensity, s.Cutoff)));
        foreach (var state in project.EffectiveStates)
            Assert.Equal(state.Muted, loaded.EffectiveStates.Single(s => s.Name == state.Name).Muted);
        Assert.NotNull(loaded.Snapshot);
        var expectedArrangement = project.Arrange();
        var actualArrangement = loaded.Arrange();
        Assert.Equal(expectedArrangement.TempoScale, actualArrangement.TempoScale);
        Assert.Equal(expectedArrangement.Cutoff, actualArrangement.Cutoff);
        foreach (var kind in Enum.GetValues<SectionKind>())
            Assert.Equal(expectedArrangement.Song[kind].Tracks.SelectMany(t => t.Notes),
                actualArrangement.Song[kind].Tracks.SelectMany(t => t.Notes));
        Assert.Equal(project.Mix, loaded.Mix);
        Assert.Equal(project.Song.Seed, loaded.Song.Seed);
        Assert.Equal("Pop", loaded.Song.Genre);
    }

    [Fact]
    public void SaveCreatesMissingFoldersAndReplacesAnOldFile()
    {
        var path = At(Path.Combine("a", "b", "p" + ProjectFile.Extension));
        ProjectFile.Save(path, Project.FromSeed(1));
        ProjectFile.Save(path, Project.FromSeed(2));
        Assert.Equal(2UL, ProjectFile.Load(path).Song.Seed);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void AFileIsWrittenWithoutAByteOrderMarkAndCarriesTheSchemaVersion()
    {
        ProjectFile.Save(At("p"), Project.FromSeed(1));
        var bytes = File.ReadAllBytes(At("p"));
        Assert.NotEqual(0xEF, bytes[0]);
        var root = JsonNode.Parse(bytes)!;
        Assert.Equal(ProjectFile.SchemaVersion, (int)root["schemaVersion"]!);
        Assert.NotNull(root["project"]);
    }

    [Fact]
    public void ABlankPathOrMissingProjectIsRefused()
    {
        Assert.Throws<ArgumentException>(() => ProjectFile.Save("", Project.FromSeed(1)));
        Assert.Throws<ArgumentException>(() => ProjectFile.Save("  ", Project.FromSeed(1)));
        Assert.Throws<ArgumentNullException>(() => ProjectFile.Save(At("x"), null!));
        Assert.Throws<ArgumentException>(() => ProjectFile.Load(""));
        Assert.Throws<ArgumentNullException>(() => ProjectFile.Load(null!));
    }

    [Fact]
    public void ALoadOfAMissingFileIsAnIoError() =>
        Assert.ThrowsAny<IOException>(() => ProjectFile.Load(At("missing")));

    [Fact]
    public void AProjectFromANewerEngineIsRefusedWithAClearMessage()
    {
        File.WriteAllText(At("new"), $"{{\"schemaVersion\":{ProjectFile.SchemaVersion + 1}}}");
        var error = Assert.Throws<InvalidDataException>(() => ProjectFile.Load(At("new")));
        Assert.Contains("newer", error.Message);
    }

    [Fact]
    public void AProjectWithoutAVersionIsNotAProject()
    {
        File.WriteAllText(At("none"), "{\"project\":{}}");
        Assert.Throws<InvalidDataException>(() => ProjectFile.Load(At("none")));
    }

    [Fact]
    public void AProjectFileInAZipIsReadFromItsProjectEntry()
    {
        ProjectFile.Save(At("plain"), Project.FromSeed(9));
        using (var zip = ZipFile.Open(At("zipped"), ZipArchiveMode.Create))
            zip.CreateEntryFromFile(At("plain"), "project.json");
        Assert.Equal(9UL, ProjectFile.Load(At("zipped")).Song.Seed);
    }

    [Fact]
    public void AZipWithoutAProjectEntryIsInvalidData()
    {
        using (var zip = ZipFile.Open(At("empty"), ZipArchiveMode.Create))
            zip.CreateEntry("other.txt");
        Assert.Throws<InvalidDataException>(() => ProjectFile.Load(At("empty")));
    }

    [Fact]
    public void ATinyOrEmptyFileIsInvalidData()
    {
        File.WriteAllBytes(At("empty"), []);
        File.WriteAllText(At("one"), "{");
        Assert.Throws<InvalidDataException>(() => ProjectFile.Load(At("empty")));
        Assert.Throws<InvalidDataException>(() => ProjectFile.Load(At("one")));
    }

    [Fact]
    public void TheExtensionsAreTheOnesTheEditorLooksFor()
    {
        Assert.StartsWith(".", ProjectFile.Extension);
        Assert.Equal(".shvlproj", ProjectFile.LegacyExtension);
    }
}

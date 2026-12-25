// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text.Json.Nodes;

namespace SHVLCHCK.Soundtrack.Core.Tests;

public sealed class Schema4Tests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("shvlchck").FullName;
    private string Path_ => Path.Combine(_folder, "test" + ProjectFile.Extension);
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private JsonObject Save(Project? project = null)
    {
        ProjectFile.Save(Path_, project ?? Project.FromSeed(1));
        return JsonNode.Parse(File.ReadAllText(Path_))!.AsObject();
    }

    private Project Load(JsonObject root)
    {
        File.WriteAllText(Path_, root.ToJsonString());
        return ProjectFile.Load(Path_);
    }

    [Fact]
    public void UnknownFieldsAreOnlyRejectedInSchema4()
    {
        var root = Save();
        root["project"]!["song"]!["typohere"] = 1;
        Assert.Contains("typohere", Assert.Throws<InvalidDataException>(() => Load(root)).Message);
        root["schemaVersion"] = 3;
        Assert.Equal(1UL, Load(root).Song.Seed);
    }

    [Theory]
    [InlineData("tempo", 0)]
    [InlineData("octave", 3)]
    [InlineData("remix", 512)]
    public void InvalidProjectFieldsAreNamed(string field, int value)
    {
        var root = Save();
        root["project"]![field] = value;
        Assert.Contains(field, Assert.Throws<InvalidDataException>(() => Load(root)).Message);
    }

    [Theory]
    [InlineData("tonic", 12)]
    [InlineData("mode", 9)]
    public void InvalidSongFieldsAreNamed(string field, int value)
    {
        var root = Save();
        root["project"]!["song"]![field] = value;
        Assert.Contains(field, Assert.Throws<InvalidDataException>(() => Load(root)).Message);
    }

    [Theory]
    [InlineData("pitch", 128)]
    [InlineData("velocity", 0)]
    [InlineData("start", -1)]
    [InlineData("length", 0)]
    public void InvalidNoteFieldsAreNamed(string field, int value)
    {
        var root = Save();
        var tracks = root["project"]!["song"]!["a"]!["tracks"]!.AsArray();
        var notes = tracks.Select(t => t!["notes"]!.AsArray()).First(n => n.Count > 0);
        notes[0]![field] = value;
        Assert.Contains(field, Assert.Throws<InvalidDataException>(() => Load(root)).Message);
    }

    [Fact]
    public void EveryBuiltInGenreStylePresetAndRemixRoundTrips()
    {
        foreach (var genre in Catalog.Genres)
            foreach (var style in Catalog.Styles)
                for (var flags = 0; flags < 16; flags++)
                {
                    var project = Project.FromSeed(1, genre.Name, style.Name) with { Remix = (Remix)flags };
                    Assert.Equal(project.Remix, Load(Save(project)).Remix);
                }
        foreach (var preset in Catalog.Presets)
            Assert.Equal(preset.Mood, Load(Save(Project.FromSeed(preset.Seed, preset.Genre, preset.Style)
                with { Mood = preset.Mood, Remix = preset.Remix })).Mood);
    }
    [Fact]
    public void PublishedSchemaListsEverySavedField()
    {
        var project = Project.FromSeed(1) with { Mood = new Mood(0.5f, 0.5f, -0.5f), Remix = Remix.Complex };
        var saved = Save(project);
        var schema = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "project.schema.json")))!;

        void Check(JsonNode? node, JsonNode description, string path)
        {
            if (node is null) return;
            if (description["anyOf"] is JsonArray variants)
                description = variants.First(v => v!["type"]?.GetValue<string>() != "null")!;
            if (description["$ref"] is JsonNode reference)
                description = schema["$defs"]![reference.GetValue<string>().Split('/')[^1]]!;
            if (node is JsonObject value)
            {
                var props = description["properties"]!.AsObject();
                Assert.Equal(props.Select(x => x.Key).Order(), value.Select(x => x.Key).Order());
                Assert.False(description["additionalProperties"]!.GetValue<bool>(), path);
                foreach (var (key, child) in value) Check(child, props[key]!, $"{path}.{key}");
            }
            else if (node is JsonArray array)
                foreach (var child in array) Check(child, description["items"]!, path);
        }
        Check(saved, schema, "root");
    }

    [Fact]
    public void PublishedSchemaLimitsMatchTheCode()
    {
        var schema = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "project.schema.json")))!;
        var defs = schema["$defs"]!;
        Assert.Equal(ProjectFile.SchemaVersion, schema["properties"]!["schemaVersion"]!["const"]!.GetValue<int>());
        var parts = Enum.GetValues<Role>().Length;
        Assert.Equal(parts, defs["section"]!["properties"]!["tracks"]!["minItems"]!.GetValue<int>());
        Assert.Equal(parts, defs["section"]!["properties"]!["tracks"]!["maxItems"]!.GetValue<int>());
        Assert.Equal(parts - 1, defs["track"]!["properties"]!["role"]!["anyOf"]![1]!["maximum"]!.GetValue<int>());
        var allRemixes = Enum.GetValues<Remix>().Aggregate(Remix.None, (all, flag) => all | flag);
        Assert.Equal((int)allRemixes, defs["project"]!["properties"]!["remix"]!["anyOf"]![1]!["maximum"]!.GetValue<int>());
        Assert.Equal(Stingers.Versions - 1, defs["stinger"]!["properties"]!["alternates"]!["maxItems"]!.GetValue<int>());
        Assert.Contains("alternates", defs["stinger"]!["required"]!.AsArray().Select(r => r!.GetValue<string>()));
    }

    [Fact]
    public void MatchingSnapshotIsUsedAndChangedInputsInvalidateIt()
    {
        var root = Save(Project.FromSeed(1) with { Mood = new Mood(0.5f) });
        var snapshot = root["project"]!["snapshot"]!;
        snapshot["tempoScale"] = 1.234;
        snapshot["arrangerVersion"] = 999;
        var tracks = snapshot["song"]!["a"]!["tracks"]!.AsArray();
        var trackIndex = Enumerable.Range(0, tracks.Count).First(i => tracks[i]!["notes"]!.AsArray().Count > 0);
        snapshot["song"]!["a"]!["tracks"]![trackIndex]!["notes"]![0]!["velocity"] = 1;
        var loaded = Load(root);
        Assert.Equal(1.234, loaded.Arrange().TempoScale);
        Assert.Equal(1, loaded.Arrange().Song.A.Tracks[trackIndex].Notes[0].Velocity);
        Assert.Equal(999, Load(Save(loaded)).Snapshot!.ArrangerVersion);
        var changed = loaded with { Mood = new Mood(-0.5f) };
        Assert.NotEqual(1.234, changed.Arrange().TempoScale);
        Assert.Null(Save()["project"]!["snapshot"]);
    }

    [Fact]
    public void Schema4RejectsInvalidChordsAndDuplicateRoles()
    {
        var root = Save();
        root["project"]!["song"]!["a"]!["chords"]!.AsArray().RemoveAt(0);
        Assert.Contains("chords", Assert.Throws<InvalidDataException>(() => Load(root)).Message);
        root = Save();
        var tracks = root["project"]!["song"]!["a"]!["tracks"]!.AsArray();
        tracks[1]!["role"] = tracks[0]!["role"]!.DeepClone();
        Assert.Contains("tracks", Assert.Throws<InvalidDataException>(() => Load(root)).Message);
    }

    [Fact]
    public void OptionalSchema4FieldsReceiveLegacyDefaults()
    {
        var root = Save();
        var body = root["project"]!.AsObject();
        foreach (var field in new[] { "instruments", "states", "layers", "stingerDefinitions", "snapshot" })
            body.Remove(field);
        var loaded = Load(root);
        Assert.NotNull(loaded.Instruments);
        Assert.Equal(8, loaded.EffectiveStates.Count);
        Assert.Equal(LayerThresholds.Default, loaded.EffectiveLayers);
        Assert.Equal(15, loaded.EffectiveStingers.Count);
    }

    [Fact]
    public void InvalidCueAndStateDataAreRejected()
    {
        var root = Save();
        root["project"]!["stingerDefinitions"]!["Victory"]!["bars"] = 0;
        Assert.Contains("stingerDefinitions", Assert.Throws<InvalidDataException>(() => Load(root)).Message);
        root = Save();
        root["project"]!["states"]!.AsArray().RemoveAt(0);
        Assert.Contains("states", Assert.Throws<InvalidDataException>(() => Load(root)).Message);
    }
}

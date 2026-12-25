// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.IO.Compression;
using System.Text.Json.Nodes;

namespace SHVLCHCK.Soundtrack.Core.Tests;

public class MigrationTests
{
    [Fact]
    public void AVersion1ProjectOpensAsAdventureChiptune()
    {
        var folder = Directory.CreateTempSubdirectory("shvlchck").FullName;
        var path = Path.Combine(folder, "old.shvlproj");
        ProjectFile.Save(path, Project.FromSeed(4));

        // Written as an earlier version did: a zip holding the JSON.
        var root = JsonNode.Parse(File.ReadAllText(path))!;
        root["schemaVersion"] = 1;
        var project = root["project"]!.AsObject();
        project.Remove("style");
        project.Remove("mix");
        project.Remove("soundFont");
        foreach (var added in (string[])["mood", "remix", "locks"]) project.Remove(added);
        project["song"]!.AsObject().Remove("genre");
        File.Delete(path);
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
        using (var writer = new StreamWriter(zip.CreateEntry("project.json").Open()))
            writer.Write(root.ToJsonString());

        var loaded = ProjectFile.Load(path);
        Directory.Delete(folder, recursive: true);
        Assert.Equal(("Adventure", "Chiptune"), (loaded.Song.Genre, loaded.Style));
        Assert.Equal(Catalog.FindStyle("Chiptune").Mix, loaded.Mix);
    }

    [Fact]
    public void AnOldProjectWithAMissingFieldIsReportedAsDamaged()
    {
        var folder = Directory.CreateTempSubdirectory("shvlchck").FullName;
        var path = Path.Combine(folder, "old.SHVLCHCK_SNDTRK_project");
        ProjectFile.Save(path, Project.FromSeed(4));

        // An earlier layout, without the break, and with a note that lost its start by hand.
        var root = JsonNode.Parse(File.ReadAllText(path))!;
        root["schemaVersion"] = 3;
        var song = root["project"]!["song"]!.AsObject();
        song.Remove("break");
        var tracks = song["a"]!["tracks"]!.AsArray();
        var note = tracks.Where(t => t!["role"]!.ToString() is not ("Drums" or "Melody")).Select(t => t!["notes"]!.AsArray()).First(n => n.Count > 0)[0]!.AsObject();
        note.Remove("start");
        File.WriteAllText(path, root.ToJsonString());

        try { Assert.Throws<InvalidDataException>(() => ProjectFile.Load(path)); }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void ProjectsAreSavedAsIndentedJson()
    {
        var folder = Directory.CreateTempSubdirectory("shvlchck").FullName;
        var path = Path.Combine(folder, "new" + ProjectFile.Extension);
        var project = Project.FromSeed(4) with { Name = "Theme" };
        ProjectFile.Save(path, project);

        var text = File.ReadAllText(path);
        var loaded = ProjectFile.Load(path);
        Directory.Delete(folder, recursive: true);
        Assert.StartsWith("{", text);
        Assert.Contains("\n  \"schemaVersion\": ", text);
        Assert.Equal("Theme", loaded.Name);
        Assert.Equal(project.Song.A.Tracks.SelectMany(t => t.Notes), loaded.Song.A.Tracks.SelectMany(t => t.Notes));
        Assert.Equal((project.Song.Seed, project.Song.Tonic, project.Song.Mode), (loaded.Song.Seed, loaded.Song.Tonic, loaded.Song.Mode));
    }

    [Fact]
    public void PlainTextThatIsNotJsonIsInvalidData()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("shvlchck").FullName, "bad" + ProjectFile.Extension);
        File.WriteAllText(path, "not json");
        Assert.Throws<InvalidDataException>(() => ProjectFile.Load(path));
    }
}

// SHVLCHCK Soundtrack Engine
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

        using (var zip = ZipFile.Open(path, ZipArchiveMode.Update))
        {
            var entry = zip.GetEntry("project.json")!;
            JsonNode root;
            using (var stream = entry.Open()) root = JsonNode.Parse(stream)!;
            root["schemaVersion"] = 1;
            var project = root["project"]!.AsObject();
            project.Remove("style");
            project.Remove("mix");
            project.Remove("soundFont");
            foreach (var added in (string[])["mood", "remix", "locks"]) project.Remove(added);
            project["song"]!.AsObject().Remove("genre");
            entry.Delete();
            using var writer = new StreamWriter(zip.CreateEntry("project.json").Open());
            writer.Write(root.ToJsonString());
        }

        var loaded = ProjectFile.Load(path);
        Directory.Delete(folder, recursive: true);
        Assert.Equal(("Adventure", "Chiptune"), (loaded.Song.Genre, loaded.Style));
        Assert.Equal(Catalog.FindStyle("Chiptune").Mix, loaded.Mix);
    }
}

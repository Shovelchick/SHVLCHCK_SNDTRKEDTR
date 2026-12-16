using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// What a project holds. The notes are stored, so a newer composer never changes an old project.
/// </summary>
public sealed record Project(Song Song, int Tempo, int Octave, string Style, Mix Mix, string? SoundFont = null)
{
    public static Project FromSeed(ulong seed, string genre = "Adventure", string style = "Chiptune")
    {
        var song = Composer.Compose(seed, genre);
        return new Project(song, song.Bpm, 0, style, Catalog.FindStyle(style).Mix);
    }
}

/// <summary>Reads and writes <c>.shvlproj</c> files: a zip holding <c>project.json</c>.</summary>
public static class ProjectFile
{
    public const int SchemaVersion = 2;
    public const string Extension = ".shvlproj";
    private const string EntryName = "project.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        IgnoreReadOnlyProperties = true,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    /// <summary>Writes to a temporary file first, so a crash cannot leave half a project behind.</summary>
    public static void Save(string path, Project project)
    {
        var root = new JsonObject
        {
            ["schemaVersion"] = SchemaVersion,
            ["project"] = JsonSerializer.SerializeToNode(project, Options),
        };
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(folder);
        var temporary = path + ".tmp";
        using (var zip = new ZipArchive(File.Create(temporary), ZipArchiveMode.Create))
        using (var stream = zip.CreateEntry(EntryName).Open())
        using (var writer = new Utf8JsonWriter(stream))
            root.WriteTo(writer);
        File.Move(temporary, path, overwrite: true);
    }

    /// <exception cref="InvalidDataException">The file is not a project this version can read.</exception>
    public static Project Load(string path)
    {
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var entry = zip.GetEntry(EntryName) ?? throw new InvalidDataException("The file holds no project.");
            using var stream = entry.Open();
            var root = JsonNode.Parse(stream);
            var version = root?["schemaVersion"]?.GetValue<int>() ?? 0;
            if (version > SchemaVersion)
                throw new InvalidDataException("The project was saved by a newer version of the engine.");
            // Version 1 had one genre, one style and no mixer.
            if (version == 1 && root!["project"] is JsonObject old)
            {
                old["style"] = "Chiptune";
                old["mix"] = JsonSerializer.SerializeToNode(Catalog.FindStyle("Chiptune").Mix, Options);
            }
            if (version < 1) throw new InvalidDataException("The file is not a soundtrack project.");
            return root!["project"].Deserialize<Project>(Options)
                ?? throw new InvalidDataException("The project is empty.");
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException("The project file is damaged.", e);
        }
    }
}

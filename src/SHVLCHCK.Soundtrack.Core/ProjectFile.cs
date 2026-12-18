// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// What a project holds. The notes are stored, so a newer composer never changes an old project.
/// </summary>
public sealed record Project(
    Song Song, int Tempo, int Octave, string Style, Mix Mix, string? SoundFont = null,
    Mood Mood = default, Remix Remix = Remix.None, Locks Locks = default,
    string Name = "", string Description = "", string Author = "", string Version = "",
    string Notes = "", string Notices = "", string Website = "")
{
    /// <summary>Starts a project from a seed.</summary>
    /// <param name="seed">Chooses the song.</param>
    /// <param name="genre">The name of a genre.</param>
    /// <param name="style">The name of a style.</param>
    /// <returns>The project, with the style's mixer.</returns>
    public static Project FromSeed(ulong seed, string genre = "Adventure", string style = "Chiptune")
    {
        var song = Composer.Compose(seed, genre);
        return new Project(song, song.Bpm, 0, style, Catalog.FindStyle(style).Mix);
    }
}

/// <summary>
/// Reads and writes <c>.SHVLCHCK_SNDTRK_project</c> files: indented JSON that can be read and edited by hand.
/// Files from earlier versions, a zip holding <c>project.json</c>, are still read.
/// </summary>
public static class ProjectFile
{
    /// <summary>The file layout this version writes.</summary>
    public const int SchemaVersion = 3;
    /// <summary>The file extension, with its dot.</summary>
    public const string Extension = ".SHVLCHCK_SNDTRK_project";
    /// <summary>The extension projects had before version 0.2.2. They are still read, and are saved with the new one.</summary>
    public const string LegacyExtension = ".shvlproj";
    private const string EntryName = "project.json";
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };


    /// <summary>Writes to a temporary file first, so a crash cannot leave half a project behind.</summary>
    /// <param name="path">Where to write.</param>
    /// <param name="project">What to write.</param>
    /// <exception cref="ArgumentNullException"><paramref name="project"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    public static void Save(string path, Project project)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(project);
        var root = new JsonObject
        {
            ["schemaVersion"] = SchemaVersion,
            ["project"] = JsonSerializer.SerializeToNode(project, CoreJson.Default.Project),
        };
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(folder);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, root.ToJsonString(Indented), new UTF8Encoding(false));
        File.Move(temporary, path, overwrite: true);
    }

    /// <param name="path">The file to read.</param>
    /// <returns>The project.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="InvalidDataException">The file is not a project this version can read.</exception>
    public static Project Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            var root = JsonNode.Parse(ReadJson(path));
            var version = root?["schemaVersion"]?.GetValue<int>() ?? 0;
            if (version > SchemaVersion)
                throw new InvalidDataException("The project was saved by a newer version of the engine.");
            // Version 1 had one genre, one style and no mixer.
            if (version == 1 && root!["project"] is JsonObject old)
            {
                old["style"] = "Chiptune";
                old["mix"] = JsonSerializer.SerializeToNode(Catalog.FindStyle("Chiptune").Mix, CoreJson.Default.Mix);
            }
            if (version < 1) throw new InvalidDataException("The file is not a soundtrack project.");
            return root!["project"].Deserialize(CoreJson.Default.Project)
                ?? throw new InvalidDataException("The project is empty.");
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException("The project file is damaged.", e);
        }
    }

    // A zip begins with the letters PK. Anything else is taken to be the JSON itself.
    private static byte[] ReadJson(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 2 || bytes[0] != (byte)'P' || bytes[1] != (byte)'K') return bytes;
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var entry = zip.GetEntry(EntryName) ?? throw new InvalidDataException("The file holds no project.");
        using var stream = entry.Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}

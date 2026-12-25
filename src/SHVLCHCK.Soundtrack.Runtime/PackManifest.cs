// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>
/// Describes an exported game pack. File names are relative to the folder the manifest is in.
/// Each looping file holds the intro and two passes of the loop (A, B, A, C); repeat from <c>LoopStart</c>.
/// <c>Break</c> is the file of the quiet four bar break with its tail, and <c>BreakFrames</c> the frames before the tail starts;
/// older packs have neither. <c>Stingers</c> names the first version of each stinger; <c>StingerVersions</c> lists every version
/// of each, first included, and is missing from older packs, which have just the one.
/// A component the pack leaves out has <see cref="NotIncluded"/> where its file name would be (see <see cref="IsIncluded"/>),
/// and no <c>StingerVersions</c> entry. <c>Setup</c> names the generated C# file of a pack made by the editor, or is
/// <see cref="NotIncluded"/> if it was left out; packs from older versions have none.
/// </summary>
public sealed record PackManifest(
    int Version, double Bpm, int SampleRate, int LoopStart, int LoopEnd,
    Dictionary<string, string> States, Dictionary<string, string> Stems,
    Dictionary<string, string> Stingers, string Outro, string Midi, string Notice,
    IReadOnlyList<StateSettings>? StateSettings = null, LayerThresholds? LayerSettings = null,
    string? Break = null, int BreakFrames = 0, Dictionary<string, string[]>? StingerVersions = null,
    string? Setup = null)
{
    /// <summary>The manifest version this release reads and writes.</summary>
    public const int CurrentVersion = 1;
    /// <summary>What the manifest says in place of a file name for a component the pack leaves out.</summary>
    public const string NotIncluded = "not-included-in-game-pack";
    /// <summary>The manifest's file name within a pack folder.</summary>
    public const string FileName = "manifest.json";
    /// <summary>The extension of a pack compressed into one file, with its dot.</summary>
    public const string ArchiveExtension = ".sndtrk";

    /// <summary>Whether a manifest entry names a file the pack holds.</summary>
    /// <param name="file">An entry of <c>States</c>, <c>Stems</c>, <c>Stingers</c>, <c>Outro</c>, <c>Break</c> or <c>Midi</c>.</param>
    /// <returns>False if the entry is missing, empty or <see cref="NotIncluded"/>.</returns>
    public static bool IsIncluded(string? file) => !string.IsNullOrWhiteSpace(file) && file != NotIncluded;

    /// <summary>Writes the manifest into a pack folder.</summary>
    /// <param name="folder">The pack folder, which must exist.</param>
    /// <exception cref="ArgumentException"><paramref name="folder"/> is empty.</exception>
    public void Save(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        File.WriteAllText(
            Path.Combine(folder, FileName), JsonSerializer.Serialize(this, PackJson.Default.PackManifest));
    }

    /// <summary>Reads one file of a pack.</summary>
    /// <param name="pack">The pack folder, or a <c>.sndtrk</c> file.</param>
    /// <param name="relative">The file's name within the pack, as the manifest gives it.</param>
    /// <returns>The file's bytes.</returns>
    /// <exception cref="InvalidDataException">The archive is damaged or holds no such file.</exception>
    public static byte[] ReadFile(string pack, string relative)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pack);
        ArgumentException.ThrowIfNullOrWhiteSpace(relative);
        if (Directory.Exists(pack))
        {
            // A name from a manifest stays inside the pack: no full path, and no way up out of the folder.
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(pack)) + Path.DirectorySeparatorChar;
            var path = Path.GetFullPath(Path.Combine(root, relative));
            var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            if (!path.StartsWith(root, comparison)) throw new InvalidDataException($"{relative} is not inside the pack.");
            return File.ReadAllBytes(path);
        }

        using var zip = ZipFile.OpenRead(pack);
        // The files sit at the top of the archive, or inside the one folder that was compressed.
        var entry = zip.Entries.FirstOrDefault(e => Normal(e.FullName) == relative)
            ?? zip.Entries.FirstOrDefault(e => Normal(e.FullName).Split('/', 2) is [_, var rest] && rest == relative)
            ?? throw new InvalidDataException($"The pack holds no {relative}.");
        using var stream = entry.Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();

        static string Normal(string name) => name.Replace('\\', '/');
    }

    /// <summary>Reads the manifest of a pack.</summary>
    /// <param name="pack">The pack folder, or a <c>.sndtrk</c> file.</param>
    /// <returns>The manifest.</returns>
    /// <exception cref="ArgumentException"><paramref name="pack"/> is empty.</exception>
    /// <exception cref="InvalidDataException">The pack cannot be read by this version.</exception>
    public static PackManifest Load(string pack)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pack);
        try
        {
            var manifest = JsonSerializer.Deserialize(
                Encoding.UTF8.GetString(ReadFile(pack, FileName)), PackJson.Default.PackManifest);
            return manifest is { Version: CurrentVersion } && manifest.Bpm > 0
                && manifest.LoopStart >= 0 && manifest.LoopEnd > manifest.LoopStart
                ? manifest
                : throw new InvalidDataException("The manifest is not one this version can read.");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("The manifest is damaged.", e);
        }
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true,
    UseStringEnumConverter = true, IgnoreReadOnlyProperties = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true)]
[JsonSerializable(typeof(PackManifest))]
internal sealed partial class PackJson : JsonSerializerContext;

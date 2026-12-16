// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text.Json;
using System.Text.Json.Serialization;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Runtime;

/// <summary>
/// Describes an exported game pack. File names are relative to the folder the manifest is in.
/// Each looping file holds the intro and two passes of the loop; repeat from <c>LoopStart</c>.
/// </summary>
public sealed record PackManifest(
    int Version, double Bpm, int SampleRate, int LoopStart, int LoopEnd,
    Dictionary<string, string> States, Dictionary<string, string> Stems,
    Dictionary<string, string> Stingers, string Outro, string Midi, string Notice)
{
    /// <summary>The manifest version this release reads and writes.</summary>
    public const int CurrentVersion = 1;
    /// <summary>The manifest's file name within a pack folder.</summary>
    public const string FileName = "manifest.json";

    /// <summary>Writes the manifest into a pack folder.</summary>
    /// <param name="folder">The pack folder, which must exist.</param>
    /// <exception cref="ArgumentException"><paramref name="folder"/> is empty.</exception>
    public void Save(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        File.WriteAllText(
            Path.Combine(folder, FileName), JsonSerializer.Serialize(this, PackJson.Default.PackManifest));
    }

    /// <summary>Reads the manifest of a pack folder.</summary>
    /// <param name="folder">The pack folder.</param>
    /// <returns>The manifest.</returns>
    /// <exception cref="ArgumentException"><paramref name="folder"/> is empty.</exception>
    /// <exception cref="InvalidDataException">The folder holds no pack this version can read.</exception>
    public static PackManifest Load(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        try
        {
            var manifest = JsonSerializer.Deserialize(
                File.ReadAllText(Path.Combine(folder, FileName)), PackJson.Default.PackManifest);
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
    RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true)]
[JsonSerializable(typeof(PackManifest))]
internal sealed partial class PackJson : JsonSerializerContext;

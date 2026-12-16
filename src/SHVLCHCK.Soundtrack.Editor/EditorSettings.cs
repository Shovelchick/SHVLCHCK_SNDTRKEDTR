// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>How the editor looks and where it keeps projects. Kept between runs.</summary>
/// <param name="Scale">The text size, as a multiple of normal.</param>
/// <param name="HighContrast">Black with white text and amber highlights.</param>
/// <param name="ProjectFolder">Where projects are saved by default, or null for the usual folder.</param>
/// <param name="AccentRed">The red part of the accent color, 0 to 1.</param>
/// <param name="AccentGreen">The green part of the accent color, 0 to 1.</param>
/// <param name="AccentBlue">The blue part of the accent color, 0 to 1.</param>
/// <param name="Tooltips">Whether hovering over a control explains it.</param>
internal sealed record EditorSettings(
    float Scale = 1, bool HighContrast = false, string? ProjectFolder = null,
    float AccentRed = 1, float AccentGreen = 1, float AccentBlue = 1, bool Tooltips = true)
{
    /// <summary>The accent color the editor starts with: white on black.</summary>
    public static readonly Vector3 DefaultAccent = Vector3.One;

    /// <summary>The accent color, used for highlights, the selected state and the notes.</summary>
    [JsonIgnore]
    public Vector3 Accent
    {
        get => new(AccentRed, AccentGreen, AccentBlue);
        init => (AccentRed, AccentGreen, AccentBlue) = (value.X, value.Y, value.Z);
    }

    public static readonly float[] Scales = [1, 1.25f, 1.5f, 2];

    /// <summary>The defaults stand in for a missing or damaged file.</summary>
    public static EditorSettings Load(string path)
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<EditorSettings>(File.ReadAllText(path)) ?? new();
            loaded = Scales.Contains(loaded.Scale) ? loaded : loaded with { Scale = 1 };
            return float.IsFinite(loaded.AccentRed + loaded.AccentGreen + loaded.AccentBlue)
                ? loaded
                : loaded with { Accent = DefaultAccent };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Losing the look of the editor is not worth interrupting anyone for.
        }
    }
}

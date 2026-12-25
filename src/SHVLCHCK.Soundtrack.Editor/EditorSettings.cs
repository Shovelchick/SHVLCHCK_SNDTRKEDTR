// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text.Json;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>How the editor shows things and where it keeps projects. Kept between runs.</summary>
/// <param name="Scale">The text size, as a multiple of normal.</param>
/// <param name="ProjectFolder">Where projects are saved by default, or null for the usual folder.</param>
/// <param name="Tooltips">Whether hovering over a control explains it.</param>
/// <param name="SoundtrackFolder">Where exported audio goes, or null for the usual folder.</param>
/// <param name="PackFolder">Where game packs go, or null for the usual folder.</param>
/// <param name="MidiFolder">Where exported MIDI files go, or null for the usual folder.</param>
/// <param name="AutosaveFolder">Where the recovery copy of unsaved work goes, or null for the usual folder.</param>
internal sealed record EditorSettings(
    float Scale = 1, string? ProjectFolder = null, bool Tooltips = true,
    string? SoundtrackFolder = null, string? PackFolder = null, string? MidiFolder = null, string? AutosaveFolder = null)
{
    public static readonly float[] Scales = [1, 1.25f, 1.5f, 2];

    /// <summary>The defaults stand in for a missing or damaged file.</summary>
    public static EditorSettings Load(string path)
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<EditorSettings>(File.ReadAllText(path)) ?? new();
            return Scales.Contains(loaded.Scale) ? loaded : loaded with { Scale = 1 };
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
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this));
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Losing the look of the editor is not worth interrupting anyone for.
        }
    }
}

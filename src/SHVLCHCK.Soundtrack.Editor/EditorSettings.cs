// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text.Json;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>How the editor looks. Kept between runs.</summary>
internal sealed record EditorSettings(float Scale = 1, bool HighContrast = false)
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
            File.WriteAllText(path, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Losing the look of the editor is not worth interrupting anyone for.
        }
    }
}

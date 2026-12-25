// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Globalization;
using System.Numerics;
using System.Text.Json;
using SHVLCHCK.Soundtrack.Core;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>
/// The editor's defaults that are meant to be edited: folder names, window and text sizes, timings, the
/// starting song and the color of each part. They live in <c>config/editor.json</c>, which the editor writes
/// when it is missing. A value that is absent or does not make sense is replaced by the built-in one.
/// </summary>
internal sealed class EditorConfig
{
    public const string FileName = "editor.json";

    /// <summary>The names of the folders made beside the program. The config folder itself cannot be renamed.</summary>
    public sealed class FolderNames
    {
        public string Projects { get; init; } = "Project";

        public string Soundtracks { get; init; } = "soundtracks";

        public string Packs { get; init; } = "sndtrk";

        public string Midi { get; init; } = "midi";

        public string Autosave { get; init; } = "autosave";
    }

    /// <summary>The size of the window, and the widest the editor itself is drawn. All in points.</summary>
    public sealed class WindowSizes
    {
        public int Width { get; init; } = 1100;

        public int Height { get; init; } = 820;

        public int ContentWidth { get; init; } = 1080;
    }

    /// <summary>The text.</summary>
    public sealed class FontSettings
    {
        public float Size { get; init; } = 17;
    }

    /// <summary>Timings.</summary>
    public sealed class AudioSettings
    {
        /// <summary>How long after a block is queued it is heard, with the dedicated audio output.</summary>
        public int OutputLatencyMs { get; init; } = 140;

        /// <summary>The same, with the fallback output.</summary>
        public int FallbackLatencyMs { get; init; } = 200;

        public int AutosaveSeconds { get; init; } = 5;
    }

    /// <summary>The song the editor starts with.</summary>
    public sealed class StartingSong
    {
        public int Seed { get; init; } = 1;

        public string Genre { get; init; } = "Adventure";

        public string Style { get; init; } = "Chiptune";
    }

    public FolderNames Folders { get; init; } = new();

    public WindowSizes Window { get; init; } = new();

    public FontSettings Font { get; init; } = new();

    public AudioSettings Audio { get; init; } = new();

    public StartingSong NewProject { get; init; } = new();

    /// <summary>Part colors as <c>#RRGGBB</c>, by lower case part name.</summary>
    public Dictionary<string, string> PartColors { get; init; } = new()
    {
        ["drums"] = "#F24D4D",
        ["bass"] = "#F7D940",
        ["harmony"] = "#5999FF",
        ["melody"] = "#59D973",
        ["percussion"] = "#FF9933",
        ["pad"] = "#B07CFF",
        ["countermelody"] = "#F266B3",
    };

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>The color of a part.</summary>
    public Vector4 Color(Role role) =>
        PartColors is not null && PartColors.TryGetValue(role.ToString().ToLowerInvariant(), out var text) && TryColor(text, out var color)
            ? color
            : new Vector4(1, 1, 1, 1);

    /// <summary>
    /// Reads the file. A missing file gives the built-in values. An unreadable one does too, and says why in
    /// <paramref name="problem"/>; the file is left alone so that it can be repaired.
    /// </summary>
    public static EditorConfig Load(string path, out string? problem)
    {
        problem = null;
        try
        {
            if (!File.Exists(path)) return new EditorConfig().Checked();
            return (JsonSerializer.Deserialize<EditorConfig>(File.ReadAllText(path), Options) ?? new()).Checked();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            problem = $"{FileName} could not be read, so the built-in values are used: {e.Message}";
            return new EditorConfig().Checked();
        }
    }

    /// <summary>Writes the built-in values if there is no file, so that they can be seen and edited.</summary>
    public static void EnsureFile(string path)
    {
        try
        {
            if (File.Exists(path)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, JsonSerializer.Serialize(new EditorConfig(), Options));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The editor works from the built-in values without the file.
        }
    }

    private static bool TryColor(string? text, out Vector4 color)
    {
        color = default;
        if (text is not { Length: 7 } || text[0] != '#'
            || !int.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
            return false;
        color = new Vector4(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);
        return true;
    }

    // A folder name is one plain name, and the config folder is not for exports.
    private static string Name(string? value, string fallback) =>
        value is { Length: > 0 } && value.Trim() is var name && name.Length > 0
        && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && name is not ("." or "..")
        && !name.Equals("config", StringComparison.OrdinalIgnoreCase)
            ? name
            : fallback;

    // The same settings with anything out of range put right.
    private EditorConfig Checked()
    {
        var standard = new EditorConfig();
        var colors = new Dictionary<string, string>();
        foreach (var (key, value) in standard.PartColors)
            colors[key] = PartColors is not null && PartColors.TryGetValue(key, out var chosen) && TryColor(chosen, out _) ? chosen : value;
        return new EditorConfig
        {
            Folders = new FolderNames
            {
                Projects = Name(Folders?.Projects, standard.Folders.Projects),
                Soundtracks = Name(Folders?.Soundtracks, standard.Folders.Soundtracks),
                Packs = Name(Folders?.Packs, standard.Folders.Packs),
                Midi = Name(Folders?.Midi, standard.Folders.Midi),
                Autosave = Name(Folders?.Autosave, standard.Folders.Autosave),
            },
            Window = new WindowSizes
            {
                Width = Math.Clamp(Window?.Width ?? 1100, 400, 8000),
                Height = Math.Clamp(Window?.Height ?? 820, 300, 6000),
                ContentWidth = Math.Clamp(Window?.ContentWidth ?? 1080, 600, 4000),
            },
            Font = new FontSettings { Size = Math.Clamp(Font?.Size ?? 17, 8, 48) },
            Audio = new AudioSettings
            {
                OutputLatencyMs = Math.Clamp(Audio?.OutputLatencyMs ?? 140, 0, 2000),
                FallbackLatencyMs = Math.Clamp(Audio?.FallbackLatencyMs ?? 200, 0, 2000),
                AutosaveSeconds = Math.Clamp(Audio?.AutosaveSeconds ?? 5, 1, 3600),
            },
            NewProject = new StartingSong
            {
                Seed = Math.Clamp(NewProject?.Seed ?? 1, 0, int.MaxValue),
                Genre = Catalog.Genres.Any(g => g.Name == NewProject?.Genre) ? NewProject!.Genre : standard.NewProject.Genre,
                Style = Catalog.Styles.Any(s => s.Name == NewProject?.Style) ? NewProject!.Style : standard.NewProject.Style,
            },
            PartColors = colors,
        };
    }
}

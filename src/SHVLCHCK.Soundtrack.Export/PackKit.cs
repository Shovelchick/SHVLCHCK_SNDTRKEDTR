// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Export;

/// <summary>
/// What goes into a game pack besides the music, so that a game can use it without asking anyone: a C# file that
/// already knows this pack's states and stingers, and instructions, including how to get the libraries that play it.
/// </summary>
public static class PackKit
{
    /// <summary>The file names of the instructions and of the C# file.</summary>
    public const string ReadmeName = "README.md", SetupName = "SoundtrackSetup.cs";

    /// <summary>
    /// Writes the instructions, and for a pack of WAV stems the C# file, into a pack folder.
    /// </summary>
    /// <param name="folder">The pack folder, which holds the manifest already.</param>
    /// <param name="packName">The pack's name, as its file is named.</param>
    /// <param name="manifest">The pack's manifest.</param>
    /// <exception cref="ArgumentNullException"><paramref name="manifest"/> is null.</exception>
    public static void Write(string folder, string packName, PackManifest manifest)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentException.ThrowIfNullOrWhiteSpace(packName);
        ArgumentNullException.ThrowIfNull(manifest);
        var playable = manifest.Stems.Count > 0 && manifest.Stems.Values.All(file => file.EndsWith(".wav", StringComparison.OrdinalIgnoreCase));

        if (playable) File.WriteAllText(Path.Combine(folder, SetupName), Setup(manifest));
        File.WriteAllText(Path.Combine(folder, ReadmeName), Readme(packName, manifest, playable));
    }

    private static string Version =>
        typeof(PackKit).Assembly.GetName().Version is { } v ? v.ToString(4) : "";

    // The states this player has a ready-made name for.
    private static readonly (string Name, string Member, string Method)[] KnownStates =
    [
        ("exploration", "Exploration", "Exploration"),
        ("combat", "Combat", "Combat"),
        ("low health", "LowHealth", "LowHealth"),
        ("safe", "Safe", "Safe"),
        ("stealth", "Stealth", "Stealth"),
        ("chase", "Chase", "Chase"),
        ("boss", "Boss", "Boss"),
        ("paused", "Paused", "Paused"),
    ];

    private static string Setup(PackManifest manifest)
    {
        var text = new StringBuilder();
        void Line(string line = "") => text.Append(line).Append('\n');
        Line("// Made by SHVLCHCK Soundtrack Editor for this pack. It is yours: change the namespace, rename it, edit it.");
        Line("// It plays the stems in the pack with SHVLCHCK.Soundtrack.Runtime, through MonoGame.");
        Line();
        Line("using System;");
        Line("using System.Collections.Generic;");
        Line("using System.IO;");
        Line("using System.Linq;");
        Line("using Microsoft.Xna.Framework.Audio;");
        Line("using SHVLCHCK.Soundtrack.MonoGame;");
        Line("using SHVLCHCK.Soundtrack.Runtime;");
        Line();
        Line("namespace YourGame; // change this to your game's namespace");
        Line();
        Line("public sealed class SoundtrackSetup : IDisposable");
        Line("{");
        Line("    private readonly StemPlayer _player;");
        Line("    private readonly SoundtrackOutput _output;");
        Line("    private readonly Dictionary<string, SoundEffect[]> _stingers = [];");
        Line("    private readonly StingerPicker _picker = new();");
        Line();
        Line("    /// <param name=\"pack\">The path of the .sndtrk file, or of the pack folder.</param>");
        Line("    public SoundtrackSetup(string pack)");
        Line("    {");
        Line("        // The music: every state's layers are in the stems, and the player fades them in and out.");
        Line("        _player = StemPlayer.Load(pack);");
        Line();
        Line("        // The stingers are short sound effects, each with several versions. Every file is read from the pack once, here.");
        Line("        var manifest = PackManifest.Load(pack);");
        Line("        foreach (var (name, file) in manifest.Stingers)");
        Line("        {");
        Line("            var files = manifest.StingerVersions is { } versions && versions.TryGetValue(name, out var all) ? all : [file];");
        Line("            _stingers[name] = [.. files.Select(f => SoundEffect.FromStream(new MemoryStream(PackManifest.ReadFile(pack, f))))];");
        Line("        }");
        Line();
        Line("        // The music plays on its own thread; Update only matters where the fallback output is used.");
        Line("        _output = new SoundtrackOutput(_player.Render);");
        Line("    }");
        Line();
        Line("    /// <summary>Call once per frame, from your Game's Update.</summary>");
        Line("    public void Update() => _output.Update();");
        Line();
        Line("    /// <summary>The state the music is in.</summary>");
        Line("    public GameState State => _player.State;");
        Line();
        Line("    /// <summary>Change to a state, on the next bar by default.</summary>");
        Line("    public void SetState(GameState state, bool onBar = true) => _player.SetState(state, onBar);");
        var offered = new List<string>();
        Line();
        Line("    /// <summary>Change to a saved state by its name.</summary>");
        Line("    public void SetStateByName(string name, bool onBar = true) => _player.SetStateByName(name, onBar);");
        foreach (var (name, member, method) in KnownStates)
        {
            if (!manifest.States.ContainsKey(name)) continue;
            offered.Add(method);
            Line();
            Line($"    /// <summary>Change to the \"{name}\" state of this pack.</summary>");
            Line($"    public void {method}() => _player.SetState(GameState.{member});");
        }
        Line();
        if (manifest.Break is not null)
        {
            Line("    /// <summary>Play the quiet four bar break, on the next bar by default. The music then returns to the start of A.</summary>");
            Line("    public void PlayBreak(bool onBar = true) => _player.PlayBreak(onBar);");
            Line();
        }
        Line("    /// <summary>Play a stinger over the music, by name. It plays a different version from the last time.</summary>");
        Line("    public void PlayStinger(string name)");
        Line("    {");
        Line("        if (_stingers.TryGetValue(name, out var versions)) versions[_picker.Next(name, versions.Length)].Play();");
        Line("    }");
        Line();
        Line("    /// <summary>Play one version of a stinger, counting from 0.</summary>");
        Line("    public void PlayStinger(string name, int version)");
        Line("    {");
        Line("        if (!_stingers.TryGetValue(name, out var versions) || versions.Length == 0) return;");
        Line("        version = Math.Clamp(version, 0, versions.Length - 1);");
        Line("        _picker.Played(name, version);");
        Line("        versions[version].Play();");
        Line("    }");
        foreach (var name in manifest.Stingers.Keys.Order(StringComparer.Ordinal))
        {
            if (offered.Contains(name) || !IsIdentifier(name)) continue;
            Line();
            Line($"    public void {name}() => PlayStinger(\"{name}\");");
        }
        Line();
        Line("    public void Dispose()");
        Line("    {");
        Line("        _output.Dispose();");
        Line("        foreach (var stinger in _stingers.Values.SelectMany(versions => versions)) stinger.Dispose();");
        Line("    }");
        Line("}");
        return text.ToString();
    }

    private static bool IsIdentifier(string name) =>
        name.Length > 0 && char.IsAsciiLetter(name[0]) && name.All(char.IsAsciiLetterOrDigit);

    private static string Readme(string packName, PackManifest manifest, bool playable)
    {
        var text = new StringBuilder();
        void Line(string line = "") => text.Append(line).Append('\n');
        var states = string.Join(", ", manifest.States.Keys);
        var stingers = string.Join(", ", manifest.Stingers.Keys);
        Line($"# {packName}");
        Line();
        Line($"A game pack made with SHVLCHCK Soundtrack Editor {Version}. It has everything your game needs to play this music.");
        Line();
        Line("## What is in this pack");
        Line();
        Line("| Path | What it is |");
        Line("| --- | --- |");
        Line($"| `{PackManifest.FileName}` | Describes the pack: tempo, loop points and the name of every file |");
        Line("| `states/` | One mix for each game state: " + states + " |");
        Line("| `stems/` | One file for each part (drums, bass, harmony, melody, percussion, pad, counter-melody), to fade in and out |");
        Line("| `stingers/` | Short sounds for events, each in " + Core.Stingers.Versions + " versions: " + stingers + " |");
        Line("| `outro.*` | The ending, to play when the music should finish |");
        if (manifest.Break is not null)
            Line($"| `{manifest.Break}` | A quiet four bar break, to play instead of the loop for a calm moment; the music then returns to the start of A |");
        Line("| `song.mid` | The song as MIDI, for a DAW |");
        if (playable)
        {
            Line($"| `{SetupName}` | C# that plays this pack, with a method for each of its states and stingers |");
        }
        Line($"| `{ReadmeName}` | This file |");
        Line();
        if (playable) PlayableInstructions(Line, packName, manifest.Break is not null);
        else
        {
            Line("## Playing it");
            Line();
            Line("The audio in this pack is Ogg Vorbis, which SHVLCHCK's own stem player cannot read. Export the pack again with");
            Line("**WAV** chosen on the FILES tab to get a C# file for MonoGame. To use these files in another engine, ");
            Line("read the next section.");
            Line();
        }
        Line("## Looping, for any engine");
        Line();
        Line($"Every mix and stem is stereo at {manifest.SampleRate} Hz and the same length. It holds the intro and then two passes of the loop, which plays A, B, A and C. ");
        Line($"Play from the start, and when you reach frame {manifest.LoopEnd} go back to frame {manifest.LoopStart}. ");
        Line($"The tempo is {manifest.Bpm:0.##} BPM, 4/4, so a bar is {4 * 60.0 / manifest.Bpm * manifest.SampleRate:0} frames. ");
        Line("Change state on a bar line. Ogg files also carry `LOOPSTART` and `LOOPLENGTH` tags.");
        if (manifest.Break is not null)
        {
            Line();
            Line($"The break is a separate one shot file. To play it, stop the loop on a bar line, play `{manifest.Break}` once, and go back to frame {manifest.LoopStart} (the start of A) after its first {manifest.BreakFrames} frames; the rest of the file is its tail, which rings on over A.");
        }
        Line();
        Line("## The music is yours");
        Line();
        Line(manifest.Notice);
        return text.ToString();
    }

    private static void PlayableInstructions(Action<string> line, string packName, bool hasBreak)
    {
        line("## Add it to your MonoGame game");
        line("");
        line($"1. **Put the pack in your game.** Copy `{packName}.sndtrk` into your game's content folder, and have it copied beside");
        line("   the game when it is built:");
        line("");
        line("   ```xml");
        line("   <ItemGroup>");
        line($"     <None Include=\"Content/{packName}.sndtrk\" CopyToOutputDirectory=\"PreserveNewest\" />");
        line("   </ItemGroup>");
        line("   ```");
        line("");
        line("   It is a zip file, and the library reads it as it is. You do not need to unzip it, but you can.");
        line("");
        line("2. **Get the libraries.** They are not in the pack. The pack's music is yours, but the code that plays it is SHVLCHCK's, and it");
        line("   comes from the SHVLCHCK Soundtrack Editor repository (https://github.com/Shovelchick/SHVLCHCK_SNDTRKEDTR). Either:");
        line("");
        line("   - **Build it.** Clone the repository, and build the solution. Add a project reference to `SHVLCHCK.Soundtrack.MonoGame` from your");
        line("     game; the other SHVLCHCK.Soundtrack projects it needs, and NAudio, come with it:");
        line("");
        line("     ```xml");
        line("     <ItemGroup>");
        line("       <ProjectReference Include=\"..\\SHVLCHCK_SNDTRKEDTR\\src\\SHVLCHCK.Soundtrack.MonoGame\\SHVLCHCK.Soundtrack.MonoGame.csproj\" />");
        line("     </ItemGroup>");
        line("     ```");
        line("");
        line("   - **Or use the built files.** Build the repository, and reference these files from its output folder:");
        line("     `SHVLCHCK.Soundtrack.Core.dll`, `.Audio.dll`, `.Runtime.dll` and `.MonoGame.dll`, with `NAudio.Core.dll`, `NAudio.Midi.dll`");
        line("     and `NAudio.Sampler.dll`, each as `<Reference Include=\"Name\"><HintPath>path/Name.dll</HintPath></Reference>`.");
        line("");
        line("   Your game keeps its own MonoGame package (DesktopGL, WindowsDX and so on). The libraries are built for .NET 11. If the projects are");
        line("   published as NuGet packages, add `SHVLCHCK.Soundtrack.MonoGame` from there instead.");
        line("");
        line($"3. **Add `{SetupName}`** to your project and change its namespace. It has a method for each state and stinger in this pack.");
        line("");
        line("4. **Use it in your Game class:**");
        line("");
        line("   ```csharp");
        line("   private SoundtrackSetup _music;");
        line("");
        line("   protected override void LoadContent()");
        line("   {");
        line($"       _music = new SoundtrackSetup(Path.Combine(AppContext.BaseDirectory, \"Content\", \"{packName}.sndtrk\"));");
        line("   }");
        line("");
        line("   protected override void Update(GameTime gameTime)");
        line("   {");
        line("       _music.Update();");
        line("       // when the game changes: _music.Combat(); _music.Exploration(); _music.PlayStinger(\"Victory\");");
        line("       base.Update(gameTime);");
        line("   }");
        line("");
        line("   protected override void UnloadContent() => _music.Dispose();");
        line("   ```");
        line("");
        line("   The music starts as soon as it is created, in the exploration state. A state change takes hold on the next bar.");
        line("   A stinger plays at once over the music; it does not wait for the beat, and the music does not duck for it.");
        line("   Every stinger has several versions, and `PlayStinger` never plays the same one twice in a row. `PlayStinger(\"Victory\", 0)` plays one version in particular.");
        if (hasBreak) line("   `_music.PlayBreak()` plays the quiet break on the next bar and then goes back to the start of A.");
        line("   The stem player has a fixed tempo and key. For music that changes live, use `SoundtrackPlayer` from the same libraries (see the manual).");
        line("");
    }
}

<div align="center">

  <img src=".github/logo/SHVLCHCK_SNDTRKEDTR.jpg" alt="SHVLCHCK_SNDTRKEDTR">

  <br>

  ![VERSION](https://img.shields.io/badge/Version-0.9.13.0-teal?style=for-the-badge)<br>
  <br>
  ![.NET](https://img.shields.io/badge/.NET-11.0-purple?style=flat-square)&nbsp;&nbsp;
  ![LANGUAGE](https://img.shields.io/badge/Language-C%23-blue?style=flat-square)&nbsp;&nbsp;
  ![FRAMEWORK](https://img.shields.io/badge/Framework-MonoGame-orange?style=flat-square)&nbsp;&nbsp;
  ![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20MacOS-lightgrey?style=flat-square)&nbsp;&nbsp;
  ![VIBECODED](https://img.shields.io/badge/VIBE_CODED-pink?style=flat-square)

</div>

# SHVLCHCK_SNDTRKEDTR

**SHVLCHCK Soundtrack Editor** (SHVLCHCK_SNDTRKEDTR) is a game soundtrack editor and runtime, written in C# on .NET 11 with MonoGame. It composes a theme from a seed, lets you shape it, and exports it either as audio files or as a game pack that your game plays and adapts while it runs.

Repository: <https://github.com/Shovelchick/SHVLCHCK_SNDTRKEDTR> · Version 0.9.13.0

## What it does

- **Composes from a seed.** The same seed, genre and style always give the same theme. Eight genres (adventure, classical, rock, pop, ambient, horror, synthwave, orchestral) in six styles (chiptune, electronic, soft pads, retro synth, handheld, and realistic through a SoundFont you provide), plus templates, locks for parts and bars you want to keep, and new variations.
- **Adapts to the game.** Seven layers (drums, bass, harmony, melody, percussion, pad, counter-melody) and eight game states (exploration, combat, low health, safe, stealth, chase, boss, paused) that change on the bar, an intensity control, crossfades between themes, stingers on the beat in the current key, ducking for dialogue, and events for beats, sections and states.
- **Mixes it.** Volume, pan, mute, solo, reverb, echo, tempo and octave, and a five-band equalizer for each part and for the whole mix.
- **Edits it.** Mood sliders (energy, tension, brightness), simple, complex, slower and sadder remixes, and a piano roll for notes.
- **Exports it.** WAV and OGG with loop points, MIDI export and import, and game packs.
- **Plays it in a game.** A runtime library for MonoGame that synthesises live, and a stem player for machines with little CPU to spare.

No SoundFont is included. Peaks are soft-clipped rather than run through a look-ahead limiter, echo and drive do not apply to SoundFont parts, and single-sample import is not built yet.

## The editor

The editor is black and white, never wider than 1080 points (with black bars beyond that), and the window cannot be narrower than 1080. The part colors on the equalizer are the one exception. Notifications, Options and Help are icon buttons at the upper right. The bottom strip has the play, stop and end buttons, with a status on each side: the project messages or the seed, and the bar and beat with beat lights.

| Tab | What is on it |
| --- | --- |
| PROJECT | Name, version, author, website, description, notes and ownership notice; save, load, new; recovery of unsaved work. A white dot on the tab shows unsaved work. |
| SONG | Template, genre and style; seed and sections; the live waveform and, under it, the whole song with a box showing where the live waveform is |
| MIXER | Per-part volume, pan, mute, solo, reverb and echo; tempo and octave |
| EQUALIZER | Five-band equalizer for each part and the master; drag the curve, tick SHOW to draw several curves |
| MOOD | Energy, tension and brightness; remixes; variations and locks |
| STATES | Game states, intensity, layers and stingers |
| EDIT | The piano roll |
| FILES | Waveform of the whole song; audio, game pack and MIDI export and import; SoundFont loader; Open folder buttons |

Every control is reachable with Tab and the arrow keys. F5 plays, F6 stops, F1 to F3 switch game state, and Ctrl+S, Ctrl+Z and Ctrl+Y save, undo and redo (Cmd on a Mac). Screen readers are not supported: the UI library draws its own controls and exposes nothing to them.

## Folders and configuration

The editor is portable. It writes nothing to your user profile; everything lives in folders beside the program, created on the first start:

| Folder | What it holds |
| --- | --- |
| `config` | `settings.json` (what Options changes) and `editor.json` (defaults: folder names, window and text sizes, audio latencies, autosave interval, the song the editor opens with, and the part colors) |
| `Project` | Saved projects, one folder for each project |
| `soundtracks` | Exported WAV and OGG files |
| `sndtrk` | Exported game packs |
| `midi` | Exported and imported MIDI files |
| `autosave` | The recovery copy of unsaved work |

Options can point the project, audio, pack, MIDI and recovery folders somewhere else. `editor.json` is read when the editor starts; a missing or senseless value is replaced by the built-in one, and a file that cannot be read is left alone while the built-in values are used. The fonts are embedded in the program.

## File formats

- **`.SHVLCHCK_SNDTRK_project`** is a project: indented JSON that you can read and edit by hand. Older `.shvlproj` files still load, and older schemas are upgraded.
- **`.sndtrk`** is a game pack: a zip file holding a folder named after the project, with `manifest.json`, one mix for each game state, one stem for each part, stingers, the outro, the break, the song as MIDI (you choose which of these go in when you export; the manifest names the rest as `not-included-in-game-pack`), a `README.md` with setup steps and a ready-to-paste `SoundtrackSetup.cs` written for that pack. Unzip one to see the layout. A pack in Ogg Vorbis gets the same files, and the stem player decodes it when it loads.

## Build and run

You need the .NET 11 SDK.

```powershell
dotnet restore SHVLCHCK.Soundtrack.slnx
dotnet build SHVLCHCK.Soundtrack.slnx -c Release
dotnet run --project src/SHVLCHCK.Soundtrack.Editor
dotnet run --project samples/SampleGame
dotnet test --solution SHVLCHCK.Soundtrack.slnx
```

### Publish the editor

This makes a self-contained program in a folder, without symbol and documentation files. It is a folder and not a single file because OpenAL Soft (`openal.dll`) is licensed under the LGPL and must stay a separate file that users can replace; see [NOTICES](docs/NOTICES.md).

```powershell
dotnet publish src/SHVLCHCK.Soundtrack.Editor -c Release -r win-x64 --self-contained `
  -p:DebugType=None -p:DebugSymbols=false -p:GenerateDocumentationFile=false `
  -o artifacts/editor-win-x64
```

For macOS use the same command with `-r osx-arm64` (Apple silicon) or `-r osx-x64` (Intel) and its own output folder. How the macOS app will be shipped is undecided, and the build has not been tried on a Mac.

- `-p:DebugType=None -p:DebugSymbols=false` leave out the `.pdb` files.
- `-p:GenerateDocumentationFile=false` leaves out the `.xml` documentation files, which the projects otherwise write.
- Ship the whole folder. It holds the program, the native libraries (`SDL2.dll` and `openal.dll` on Windows) and a `licenses` folder with the license texts, which must go with it.
- Do not add `-p:PublishSingleFile=true`: it packs OpenAL Soft inside the program, where users cannot replace it.
- The SHVLCHCK libraries are in the folder, but a game pack still has none: a pack's README tells you where to get the libraries for your game.
- The `config`, `Project` and other folders are created beside the program, so put the folder where you can write to it.

## Use a game pack in a MonoGame game

1. Copy the `.sndtrk` file into your game's content folder and have it copied beside the game when it is built (`<None Include="Content/theme.sndtrk" CopyToOutputDirectory="PreserveNewest" />`).
2. Get the libraries. They are not in the pack. Clone this repository and add a project reference from your game to `src/SHVLCHCK.Soundtrack.MonoGame` (it brings the other SHVLCHCK.Soundtrack projects with it), or build it and reference the built DLLs. Keep your own MonoGame package (DesktopGL, WindowsDX and so on). The packages are not published to NuGet yet; they are licensed under Apache 2.0 and `dotnet pack SHVLCHCK.Soundtrack.slnx -c Release -o artifacts` makes them (see [src/PACKAGE.md](src/PACKAGE.md)).
3. Copy the pack's `SoundtrackSetup.cs` into your project and change its namespace. It has methods for the built-in states present in that pack, `SetStateByName` for extra states, and methods for each stinger.
4. Use it in your `Game` class:

```csharp
private SoundtrackSetup _music;

protected override void LoadContent() =>
    _music = new SoundtrackSetup(Path.Combine(AppContext.BaseDirectory, "Content", "theme.sndtrk"));

protected override void Update(GameTime gameTime)
{
    _music.Update();
    // when the game changes: _music.Combat(); _music.Exploration(); _music.PlayStinger("Victory");
    base.Update(gameTime);
}

protected override void UnloadContent() => _music.Dispose();
```

A state change takes hold on the next bar. A stinger plays at once over the music, without waiting for the beat. The stem player has a fixed tempo and key.

### Live synthesis instead of stems

The runtime can synthesise the music as it plays, which adds tempo, mood and key-aware stingers at a cost in CPU:

```csharp
var music = new SoundtrackPlayer();
var output = new SoundtrackOutput(music.Render);
var project = ProjectFile.Load(projectPath);
var arrangement = project.Arrange();
music.Play(arrangement.Song, bpm: project.Tempo * arrangement.TempoScale, sound: Sound.From(project, cutoff: arrangement.Cutoff));

music.SetState(GameState.FromProject(project, "combat"));    // takes effect on the next bar
music.SetIntensity(0.7f);
music.GoTo(SectionKind.B);           // at the next four bar phrase
music.Stinger(StingerKind.Victory);  // on the next beat, in the current key
music.Duck();                        // make room for dialogue
music.End();                         // outro, then silence

music.Event += e => { };             // beats, sections, states, stingers, end

music.Update();                      // once per frame, raises events
output.Update();                     // once per frame
output.Dispose();                    // on exit
```

Choose either live or stem output, unless you mean to mix separate streams. The manual's game integration chapter covers both in full.

## Platforms

Tested on Windows 11 only. The CI workflow builds and tests on Windows, Ubuntu and macOS once pushed. An iOS library using the packages compiles but has not run. An Android build fails on this machine inside MonoGame 3.8.6.1 itself (its OpenAL package carries Linux libraries the Android build rejects), with or without this engine. Consoles are untested; where the dedicated audio stream is unavailable, `SoundtrackOutput` falls back to MonoGame's own, which needs `Update` every frame.

## Documentation

- [Project file schema 5](docs/schema/project.schema.json): saved instruments, arrangement snapshots, game states, thresholds and stinger definitions
- [Manual](docs/man/README.md): getting started, composing, sound and adaptation, projects and exports, game integration, reference
- [Changelog](docs/CHANGELOG.md) and [release notes](docs/rn/)
- [Architecture and plan](docs/ARCHITECTURE.md)
- [Third-party notices](THIRD-PARTY-NOTICES.md)

## License and your music

The code is copyright 2026 A Pretty Cool Program and distributed under the [Apache 2.0 License](https://www.apache.org/licenses/LICENSE-2.0). The Roboto fonts inside the editor keep their own license.

Music you create with SHVLCHCK Soundtrack Editor is yours. Its authors claim no rights to it and ask for no royalties or credit. Samples, SoundFonts and MIDI files that you import keep their own licenses.

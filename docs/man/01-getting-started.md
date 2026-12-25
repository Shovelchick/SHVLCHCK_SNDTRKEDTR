# 1. Installation and first soundtrack

[Manual contents](README.md) · [Next: Composition and editing](02-composing.md)

## Requirements

| Component | Requirement |
| --- | --- |
| Editor and sample game | .NET 11 SDK (repository selects 11.0.100, rolling forward to latest feature band) |
| Libraries | .NET 10 or 11; repository compiles with C# 15 |
| Desktop framework | MonoGame DesktopGL 3.8.6.1 |
| Editor UI | Own immediate-mode interface code (`Ui/`), drawn with MonoGame |
| Hardware/environment | Interactive graphical desktop with supported OpenGL and usable audio output |
| Development | Git checkout of the repository, access to restore its NuGet dependencies |
| Realistic instrument sounds | Optional, user-supplied `.sf2` SoundFont; none is included |

The editor is a desktop application, not a browser application. Windows 11 is the platform
reported as tested in the project README. CI is configured to build, test and pack for Windows,
Ubuntu and macOS, which is not proof of successful interactive editor/audio operation on each.
Consult [platform notes](06-reference.md#platform-and-deployment-notes) before shipping a game.

## Build and launch

Get the code from https://github.com/Shovelchick/SHVLCHCK_SNDTRKEDTR, and open a terminal at the root of the
checkout (the directory containing `SHVLCHCK.Soundtrack.slnx`). For example:

```sh
git clone https://github.com/Shovelchick/SHVLCHCK_SNDTRKEDTR.git
cd SHVLCHCK_SNDTRKEDTR
dotnet --info
dotnet restore SHVLCHCK.Soundtrack.slnx
dotnet build SHVLCHCK.Soundtrack.slnx -c Release
dotnet run --project src/SHVLCHCK.Soundtrack.Editor
```

The dotnet commands also work in PowerShell from the repository root. Restore may need network
access. Full solution verification requires SDK/runtime support for both target frameworks;
install the appropriate SDKs/runtimes through your normal development environment.

Expected result: a resizable window titled **SHVLCHCK_SNDTRKEDTR** with the version number, initially displaying
the SONG tab and a generated Adventure/Chiptune theme with seed 1. If a previous session left
unsaved work, resolve the recovery dialog first (see [recovery](04-projects-and-exports.md#recover-unsaved-work)).
The initial song does not start playing until requested.

For a previously built Debug editor, run without building:

```sh
dotnet run --project src/SHVLCHCK.Soundtrack.Editor --no-build
```

Use `--no-build` only when matching, up-to-date build outputs exist.

## Editor orientation

The editor is a title, a line of tabs and a fixed status strip. It is never wider than 1080 points:
in a wider window, black bars fill the sides. The window cannot be made narrower than 1080.
The only color scheme is black and white.

| Area | What to find |
| --- | --- |
| Title, upper right | Three icon buttons: Notifications (page icon: who owns the software), Options (gear), Help (question mark) |
| PROJECT | FILE (NEW, project file name, SAVE, LOAD), then NAME, VERSION, AUTHOR, WEBSITE, DESCRIPTION, NOTES, NOTICES and the OWNERSHIP text. A white dot after PROJECT means unsaved changes |
| SONG | Template, Genre and Style; seed and sections; a live waveform of the sound as it plays, and under it the whole song with a box showing where the live waveform is |
| MIXER | Tempo and octave; per-role volume, pan, reverb, echo, mute, solo; shared effects; a note about SoundFonts |
| EQUALIZER | Five bands for each part and for the whole mix, with a curve showing the result |
| MOOD | Energy, tension, brightness, remix checkboxes and variation locks |
| STATES | Game state, intensity, stingers, the game simulator and the layer meters |
| EDIT | Section selector, part checkboxes, editable note grid and bar locks |
| FILES | Waveform of the whole song; audio (WAV/OGG) export; game pack and batch export; MIDI import and export; SoundFont loader; an Open folder button for each export |
| Bottom strip | In the middle, the play, stop and end buttons. On the left, `Seed` and the song's seed number, followed by as much of the genre, style, key and tempo as fits (on PROJECT, the messages about what has just been saved or loaded; on FILES, nothing yet). On the right, the playing section, bar and beat with four round beat lights: red on the current beat, white on the others, and white rings when nothing plays. Other messages, such as export results and audio errors, appear under the row |

There are no undo or redo buttons. Use Ctrl+Z and Ctrl+Y (Cmd on a Mac).

Hover over controls to read their tooltips (enabled by default). Scroll horizontally or vertically
if controls do not fit the window. The status strip shows the **composed** tempo and key;
the MOOD tab reports the arranged playing tempo/mode.

## Quick start: make an adaptive overworld theme

1. On **SONG**, choose **Overworld** in **Template**. This uses Adventure, Chiptune and seed 1.
2. Press the Play icon at the left of the bottom strip (F5). Listen to the intro and main body.
3. Open **STATES** and choose **Combat** (F2). Wait until the bar changes, then watch the layer meters rise and
   listen for the additional drums and percussion.
4. Choose **Low health** (F3). Listen for the darker sound and reduced melody.
5. Return to **Exploration** (F1). On **MIXER**, set **Tempo** to a comfortable value, such as 100 BPM.
6. Still on **MIXER**, adjust the melody or bass volume. Avoid soloing a muted
   part while comparing states.
7. Choose **MOOD**, adjust one control and release it. Press Play if not playing.
8. Open **PROJECT**, type a file name such as `overworld-demo` under FILE and click **SAVE**.
   Choose a location for the `.SHVLCHCK_SNDTRK_project` file. SAVE is enabled after a project
   change. Fill in NAME and the other fields if you like.
9. On **STATES** select Exploration, then open **FILES** and click **Export WAV**. The status strip should
   report the two output filenames, saved in the `soundtracks` folder.
10. For game integration, on **FILES** choose WAV and click **Export game pack**.
    Wait for the success message; do not close the editor while it is exporting.

You now have an editable project and audio assets. A game pack includes synchronized stems,
state mixes, stingers, an outro, song MIDI and a manifest. For exact output locations and
loop behavior, see [exports](04-projects-and-exports.md).

## Your first playback check

- A beat indicator advances through the four beats of a bar.
- The current state is highlighted and layer meters respond to changes.
- The transport Stop icon (F6) stops playback; End requests an outro instead.
- Export and save messages appear at the bottom of the window.

If audio is missing or the window fails to open, use the
[troubleshooting table](06-reference.md#troubleshooting).

Source references: [editor entry point](../../src/SHVLCHCK.Soundtrack.Editor/Program.cs),
[editor UI](../../src/SHVLCHCK.Soundtrack.Editor/EditorGame.cs),
[editor model](../../src/SHVLCHCK.Soundtrack.Editor/EditorModel.cs),
[SDK selection](../../global.json), [dependency versions](../../Directory.Packages.props).

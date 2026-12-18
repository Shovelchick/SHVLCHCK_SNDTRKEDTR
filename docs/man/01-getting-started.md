# 1. Installation and first soundtrack

[Manual contents](README.md) · [Next: Composition and editing](02-composing.md)

## Requirements

| Component | Requirement |
| --- | --- |
| Editor and sample game | .NET 11 SDK (repository selects 11.0.100, rolling forward to latest feature band) |
| Libraries | .NET 10 or 11; repository compiles with C# 15 |
| Desktop framework | MonoGame DesktopGL 3.8.6.1 |
| Editor UI | Hexa.NET.ImGui 2.2.9 |
| Hardware/environment | Interactive graphical desktop with supported OpenGL and usable audio output |
| Development | Git checkout of the repository, access to restore its NuGet dependencies |
| Realistic instrument sounds | Optional, user-supplied `.sf2` SoundFont; none is included |

The editor is a desktop application, not a browser application. Windows 11 is the platform
reported as tested in the project README. CI is configured to build, test and pack for Windows,
Ubuntu and macOS, which is not proof of successful interactive editor/audio operation on each.
Consult [platform notes](06-reference.md#platform-and-deployment-notes) before shipping a game.

## Build and launch

Open a terminal at the root of the existing checkout (the directory containing
`SHVLCHCK.Soundtrack.slnx`). On macOS, for example:

```sh
cd ~/Repositories/SCG/SHVLCHCK_SoundtrackEngine
dotnet --info
dotnet restore SHVLCHCK.Soundtrack.slnx
dotnet build SHVLCHCK.Soundtrack.slnx -c Release
dotnet run --project src/SHVLCHCK.Soundtrack.Editor
```

The dotnet commands also work in PowerShell from the repository root. Restore may need network
access. Full solution verification requires SDK/runtime support for both target frameworks;
install the appropriate SDKs/runtimes through your normal development environment.

Expected result: a resizable window titled **SHVLCHCK Soundtrack Editor**, initially displaying
the Song tab and a generated Adventure/Chiptune theme with seed 1. If a previous session left
unsaved work, resolve the recovery dialog first (see [recovery](04-projects-and-exports.md#recover-unsaved-work)).
The initial song does not start playing until requested.

For a previously built Debug editor, run without building:

```sh
dotnet run --project src/SHVLCHCK.Soundtrack.Editor --no-build
```

Use `--no-build` only when matching, up-to-date build outputs exist.

## Editor orientation

The editor is divided into persistent controls, five task-specific tabs, and a fixed status strip.

| Area | What to find |
| --- | --- |
| Header, upper right | Notices (document icon), Options (gear), Help (question mark) |
| Project row | Project name, Save, Load, undo and redo arrows, unsaved indicator |
| Sound row | Template, Genre and Style selectors; SoundFont reminder when applicable |
| Song | Seed, transport, tempo, octave, sections, stingers, WAV export; state and layer simulator |
| Sound and mixer | Per-role volume, pan, reverb, echo, mute, solo; shared effects; SoundFont loader |
| Mood and remix | Energy, tension, brightness, remix checkboxes and variation locks |
| Notes | Section and role selector, editable note grid, bar locks and waveform |
| Files | WAV/OGG pack format, pack and batch export, MIDI import/export |
| Bottom strip | Actual song seed, original key/tempo, playback section/bar/beat, messages and audio errors |

Hover over controls to read their tooltips (enabled by default). Scroll horizontally or vertically
if controls do not fit the window. The status strip shows the **composed** tempo and key;
the Mood and remix tab reports the arranged playing tempo/mode.

## Quick start: make an adaptive overworld theme

1. Choose **Overworld** in **Template**. This uses Adventure, Chiptune and seed 1.
2. Open **Song** and press the Play icon (F5). Listen to the intro and main body.
3. Choose **Combat** (F2). Wait until the bar changes, then watch the layer meters rise and
   listen for the additional drums and percussion.
4. Choose **Low health** (F3). Listen for the darker sound and reduced melody.
5. Return to **Exploration** (F1). Set **Tempo** to a comfortable value, such as 100 BPM.
6. Choose **Sound and mixer** and adjust the melody or bass volume. Avoid soloing a muted
   part while comparing states.
7. Choose **Mood and remix**, adjust one control and release it. Press Play if not playing.
8. Type a project name such as `overworld-demo` and click **Save**. Choose a location for
   the `.shvlproj` file. Save is enabled after a project change.
9. Return to **Song**, select Exploration and click **Export WAV**. The status strip should
   report the two output filenames in the configured projects folder.
10. For game integration, open **Files**, choose WAV and click **Export game pack**.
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

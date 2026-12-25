# 6. Reference and troubleshooting

[Manual contents](README.md) · [Previous](05-game-integration.md)

## The editor.json file

The first time the editor runs it writes `config/editor.json` with its built-in defaults, so that you can see
and change them. It is read when the editor starts. A value that is missing, or does not make sense, is replaced by
the built-in one; if the file cannot be read at all, the editor says so and uses the built-in values without
touching the file. Delete the file to get a fresh one.

| Setting | Built-in value | Meaning |
| --- | --- | --- |
| `folders.projects`, `soundtracks`, `packs`, `midi`, `autosave` | `Project`, `soundtracks`, `sndtrk`, `midi`, `autosave` | Names of the folders made beside the program. One plain name each; `config` is not allowed. Options can still point each one somewhere else |
| `window.width`, `height` | 1100, 820 | Size of the window when it opens |
| `window.contentWidth` | 1080 | The widest the editor is drawn, and the narrowest the window can be (600 to 4000) |
| `font.size` | 17 | Text size (8 to 48) |
| `audio.outputLatencyMs`, `fallbackLatencyMs` | 140, 200 | How long after a block is queued it is heard, with the dedicated and the fallback output |
| `audio.autosaveSeconds` | 5 | How often unsaved work is saved for recovery |
| `newProject.seed`, `genre`, `style` | 1, Adventure, Chiptune | The song the editor opens with |
| `partColors` | drums `#F24D4D`, bass `#F7D940`, harmony `#5999FF`, melody `#59D973`, percussion `#FF9933`, pad `#B07CFF`, countermelody `#F266B3` | The color of each part, as `#RRGGBB`. The master stays white |

The `config` folder's own name, the settings you change in Options (`settings.json`) and the file formats are not in
this file.

## Keyboard controls and settings

The Help icon (question mark, upper right) displays the shortcut list. The Options icon (gear)
opens the tooltip and folder settings. The Notifications icon (page) displays the ownership
notice. Hover tooltips explain individual controls.

![The Help panel on the PROJECT tab: a short description of the tab, the keyboard shortcuts and a tip about tooltips](images/help-panel.png)

Help changes with the tab: the first section describes the tab you are on, and the keyboard and tips sections
are the same everywhere.

| Shortcut | Action |
| --- | --- |
| Tab and arrow keys | Navigate supported controls |
| Space or Enter | Activate focused controls |
| F5 / F6 | Play or restart / Stop |
| F1 / F2 / F3 | Exploration / Combat / Low health |
| Ctrl+S / Ctrl+Z / Ctrl+Y | Save / Undo / Redo on Windows and Linux |
| Cmd+S / Cmd+Z / Cmd+Y | Advertised macOS equivalents in Help |
| Enter in seed input | Generate the entered seed |

There are no undo or redo buttons. While typing,
undo belongs to the text input rather than the project. The custom piano roll uses
pointer clicks; screen-reader accessibility and full keyboard-only note editing are
not established.

**Options** supports Show tooltips and the folders for projects, exported audio, game packs and
MIDI files (each with Browse and Default). Options persist in `settings.json` in the `config`
folder beside the program, which cannot be moved. The color scheme is black and white and cannot be
changed. Settings files from earlier versions that mention an accent color or high contrast still load;
those values are ignored.

The settings model supports text scales of 1, 1.25, 1.5 and 2 (100–200%), but the current
Options panel does not expose a text-size selector. Do not depend on the older README's
reference to View and help for that setting. Resizing and scrolling remain available.
The built-in screenshot command can exercise the supported scales.

## Troubleshooting

| Symptom | Check and recovery |
| --- | --- |
| dotnet command missing or SDK selection fails | Run `dotnet --info`. Select/install the required SDK through your normal toolchain. |
| Restore fails | Check the configured NuGet sources, connectivity and package cache; do not alter package versions simply to work around the failure. |
| Window fails to open / NoSuitableGraphicsDeviceException | Run in an interactive graphical session with a supported GPU/driver and DesktopGL/OpenGL. A headless or restricted session may fail before the window appears. Capture the exception for reporting. |
| No music | Press Play. Check system audio output, role mute/solo, active state, intensity and mixer. Read the bottom strip for fallback/audio errors. |
| Audio gaps | Check dedicated audio underruns or fallback status, device availability and game frame time. Try a simpler sound or WAV stems; confirm output updates every frame. |
| Combat/section change appears delayed | Wait until the next bar or phrase; examine pending state/section. At 60 BPM a four-bar phrase is 16 seconds. |
| Low health sounds muffled | Intended 800 Hz filter and melody exclusion; switch states to compare. |
| Specific layer silent | Intensity threshold, mute/solo, state exclusion, remix or an empty role can suppress it. |
| Realistic sounds synthetic | Load a readable licensed .sf2 file and choose Realistic. Verify the loaded path; simple synth fallback is intentional without a bank. |
| Echo controls disabled | Sampled SoundFont sound does not support the per-role echo path. |
| Part equalizer rows disabled | A SoundFont plays every part through one sampler. Use the Master row, or switch to a synth style. |
| Note click has no effect | Inspect the displayed section and the part ticked last, which is the one clicks change. If viewing shaped notes, use Keep it and edit. Pitched notes snap to scale pitches. |
| Locked notes changed | Locks affect Vary the rest only, not full generation, genre/templates, manual edits or arrangement transforms. |
| Waveform out of date | Click Draw/Redraw after changes or choosing a new state. |
| Save disabled | No project changes are pending. Change a project control or generate a new theme first. |
| Cannot find project or exports | Read the **Saved in** line under the export button on FILES, and check the Folders in Options. Exports go to the folder of the project you last saved or opened, unless Options sets a folder for audio, game packs or MIDI. |
| Native dialog unavailable | Use typed MIDI/SoundFont paths; Save/Load can use project-folder fallbacks. macOS uses osascript, Windows PowerShell/WinForms, Linux zenity or kdialog. |
| Recovery prompt keeps returning | Recover then save, or discard only if you no longer need the unsaved work. Verify that the `config` folder beside the program is writable. |
| Project rejected | Check the reported field and value. Schema 5 rejects unknown fields; use the [project schema](../schema/project.schema.json) for canonical names. Older ZIP projects remain supported. Preserve the original. |
| Batch export skips files | Only saved `.SHVLCHCK_SNDTRK_project` and `.shvlproj` files directly in the projects folder are included, not those saved in a project's own folder. Inspect reported failures and bank paths. |
| Project details gone after choosing a template | A template starts a fresh project and clears NAME, AUTHOR and the other details. Choose the template first, then fill them in. |
| Pack overwrites an old version | Use a separate export destination or archive earlier packs before exporting again. |
| Loop repeats intro / clicks at seam | Check player loop-point support and use manifest frame bounds or the loop-only WAV. Test the actual target decoder. |
| StemPlayer cannot read pack | Verify the manifest and relative files; stems must be 48 kHz stereo, WAV (16-bit) or Ogg Vorbis. |
| MIDI sounds different in another program | MIDI is note data; instrument, effects, key handling and tempo interpretation depend on the host. |

## Repository component reference

| Component | Responsibilities | Depends on |
| --- | --- | --- |
| [Core](../../src/SHVLCHCK.Soundtrack.Core/) | Song, notes, theory, generator, catalog, project file, mood/remix, history and locks | .NET base libraries |
| [Audio](../../src/SHVLCHCK.Soundtrack.Audio/) | Sequencer, synth instruments, SoundFont bank, role buses, effects, renderer, MIDI files, SoundFont player | Core |
| [Runtime](../../src/SHVLCHCK.Soundtrack.Runtime/) | Adaptive states, transitions, stingers, music events, manifest and stem playback | Audio, Core |
| [MonoGame](../../src/SHVLCHCK.Soundtrack.MonoGame/) | Output adapter, OpenAL and fallback | Runtime, MonoGame |
| [Export](../../src/SHVLCHCK.Soundtrack.Export/) | Offline render, WAV/OGG, MIDI and pack write | Runtime/Audio/Core; OggVorbisEncoder |
| [Editor](../../src/SHVLCHCK.Soundtrack.Editor/) | Desktop UI, edit model, dialogs, local settings and export orchestration | MonoGame adapter, Export, DesktopGL |
| [SampleGame](../../samples/SampleGame/) | Reference game and keyboard-driven runtime demonstration | MonoGame adapter |
| [Tests](../../tests/) | Unit and integration tests organized by library | xUnit v3, Microsoft.Testing.Platform |
| [Spikes](../../spikes/) | Historical feasibility experiments | See spike README |

The composition and playback pipeline:

```mermaid
flowchart TD
    Input[Seed and genre] --> Compose[Composer]
    Compose --> Song[Song data]
    Project[Saved project or MIDI import] --> Song
    Song --> Arrange[Arranger]
    Mood[Mood and remix] --> Arrange
    Arrange --> Render[Sequencer and renderer]
    Sound[Style, instruments and mixer] --> Render
    State[Game state and intensity] --> Render
    Render --> Live[Live audio output]
    Render --> Export[Offline audio and game packs]
    Arrange --> Midi[MIDI export]
```

The song is note data until the rendering stage; the runtime controls the audible layer
gains and transitions. Offline export uses the same rendering components and supplied
state settings. MIDI export instead writes arranged note data. The editor is not a
dependency of the runtime.

Genre definitions are embedded JSON resources under Core/Genres; style definitions under
Core/Styles. To add another built-in genre/style, define compatible data, update the
catalog's explicit resource list and test generation/playback for all combinations.
Do not assume that dropping a JSON file next to the editor registers it automatically.
Preserve the composer version contract when a generation change alters old seeds.

## Testing and developer verification

Run from the repository root. These commands are also used by CI, except the editor
smoke tour is an additional graphical check:

```sh
dotnet build SHVLCHCK.Soundtrack.slnx -c Release
dotnet test --solution SHVLCHCK.Soundtrack.slnx -c Release --no-build
dotnet pack SHVLCHCK.Soundtrack.slnx -c Release --no-build -o artifacts
```

The test suite covers composer determinism, project migration, shaping, stingers,
renderer and SoundFont behavior, runtime transitions/revisions, editor model, and
audio/MIDI/pack output. A passing test suite does not verify actual device playback,
latency, screen appearance, accessibility or every platform.

Before shipping, exercise the editor workflow and [sample game](05-game-integration.md#run-the-supplied-sample),
confirm responsive state transitions and audio, round-trip a project, export WAV/OGG
and MIDI, test loops and stem playback on the target. Review pack contents and licenses.
See the [screenshot guide](screenshots.md) for the unattended UI smoke command.

## Platform and deployment notes

- The project README reports Windows 11 testing; the CI matrix covers build/test/pack on
  Windows, Ubuntu and macOS. Verify current CI results and interactive runtime behavior
  on your actual target.
- The source contains macOS-specific clipboard, high-resolution handling and real-time
  audio thread support. These are implementation features, not guarantees of every Mac
  hardware or OS configuration.
- The README reports an iOS library build but not on-device playback; Android build
  problems in the dependency's OpenAL package; consoles are untested.
- Platform-specific MonoGame output fallback must be serviced from the game loop.
  Package the required native dependencies using your game's platform-specific policy.
- The current editor is not a packaged NuGet application. Runtime libraries are
  packable; no published package availability is assumed.

## Known limitations

- No bundled SoundFont or commercial music assets; imported media require appropriate
  rights and external banks need valid deployed locations.
- No single-sample or SFZ import, DAW-class piano editing, arbitrary plugin host,
  look-ahead limiter or LUFS loudness normalization.
- The engine uses a 4/4 grid, Major, Minor, Mixolydian and Dorian modes and seven roles with existing genre
  patterns; seed generation is not a substitute for unrestricted composition.
- Sampled sound does not support synth echo/drive effects.
- Stem playback reads WAV and Ogg Vorbis packs only; fixed tempo/key/notes and no live cue/event interface
  for stems; memory use grows with pack length, and an OGG pack takes the same memory as a WAV one once decoded.
- No MP3/FLAC export in the current audio format list.
- Batch export finds only projects saved directly in the projects folder, not in a folder of their own.
- Choosing a template clears the project's NAME, AUTHOR and other details.
- The custom-drawn controls do not expose screen-reader semantics; keyboard and
  scale features are limited as described above.
- The pictures in this manual were captured on Windows 11 only. See [screenshot guide](screenshots.md).

## Report a reproducible issue

Include the engine revision/version, OS/architecture, .NET SDK, the exact steps or command,
expected versus actual behavior, genre/style/seed, whether a SoundFont was used, and any
visible error text. For audible gaps include the output backend/fallback reason, underrun
count and runtime conditions. Share a minimal synthetic project if possible; do not share
licensed SoundFont or MIDI data without permission. For rendering/UI bugs, include a
screenshot of the relevant tab (with sensitive paths removed).

Source references: [settings](../../src/SHVLCHCK.Soundtrack.Editor/EditorSettings.cs),
[editor](../../src/SHVLCHCK.Soundtrack.Editor/EditorGame.cs),
[dialogs](../../src/SHVLCHCK.Soundtrack.Editor/FileDialogs.cs),
[CI workflow](../../.github/workflows/build.yml),
[root README](../../README.md), [architecture plan](../ARCHITECTURE.md).

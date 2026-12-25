❰ [Back to repository main page](../README.md)

# Changelog

SHVLCHCK Soundtrack Editor (SHVLCHCK_SNDTRKEDTR). Each release has its own [release notes](rn/).

## 0.9.13.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.13.0.md) for more details.

- Choosing a template keeps the project's NAME, VERSION, AUTHOR, WEBSITE, DESCRIPTION, NOTES and NOTICES. Only the music changes. NEW still clears them.
- "Export all saved projects" also finds projects saved in their own folders, exports each project once and skips recovery files.
- On STATES the seven layer meters are in two columns under the simulator, so all are visible at the default window size and at the minimum width without scrolling.
- The manual describes the fixes.
- The version is 0.9.13.0.

## 0.9.12.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.12.0.md) for more details.

- The FAQ, known issues, notices, roadmap and troubleshooting documents are written.
- The license texts of MonoGame, NVorbis, SDL, OpenAL Soft, OggVorbisEncoder and Roboto are in a new `licenses` folder, and a build or publish of the editor copies them beside the program.
- `THIRD-PARTY-NOTICES.md` and `docs/NOTICES.md` list the same libraries, versions and licenses.
- The editor is published as a folder, not a single file, so OpenAL Soft (LGPL) stays a separate file that users can replace.
- The manual has 20 real screenshots of the 0.9.12.0 editor (every tab, the game pack panel, the export progress bar, the NEW, recovery and project folder prompts, Options and Help), and a new "Key ideas" page that explains seeds, genres, styles, parts, sections, mood, states, stingers, loops, stems and packs.
- The manual's folder text now matches the editor: exports follow the project's own folder, and choosing a template clears the project details.
- The version is 0.9.12.0.

## 0.9.11.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.11.0.md) for more details.

- Closing the editor during an export no longer leaves a half-written file: the editor waits for the export to finish, and audio is written to a temporary file and renamed when complete.
- The export progress bar shows on every tab, not only FILES.
- "Save and start new" keeps the save's message ("Saved ... Started a new project.").
- The version is 0.9.11.0.

## 0.9.10.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.10.0.md) for more details.

- A **NEW** button left of the file name on the PROJECT tab starts a new project. With unsaved work it asks: "Save and start new", "Start new" or "Keep working".
- The game pack panel has smaller tick boxes with more room between them, and a tick box for the generated C# file (`SoundtrackSetup.cs`). A pack without it says so in `manifest.json` (`setup`) and in its README, which then shows how to use `StemPlayer` directly.
- Exporting audio, a game pack (also a batch) or MIDI shows a progress bar and what is being done, and runs in the background.
- The version is 0.9.10.0.

## 0.9.9.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.9.0.md) for more details.

- **Export game pack** opens a panel to choose what goes in the pack: each game state's mix, each part's stem, each of the 15 stingers, the outro, the break and the MIDI file, with an **Include all components** button, a size estimate and a button to clear every choice.
- A component left out is still listed in manifest.json, as `not-included-in-game-pack`, and the pack's README.md lists what was left out.
- The game library and the generated SoundtrackSetup.cs cope with a pack that leaves things out: a missing stinger or break does nothing, a missing part is silent, and a pack with no stems says so when loaded.
- The loop points no longer depend on a looping file having been written.
- The version is 0.9.9.0.

## 0.9.8.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.8.0.md) for more details.

- The editor's settings file is written to a temporary file first, so a crash while saving cannot leave a broken file.
- A NaN sample from an effect becomes silence instead of a click.
- Text boxes move the caret and delete by whole characters, so emoji and accented letters are not split.
- `MacClipboard` is renamed `SystemClipboard`, and `docs/ARCHITECTURE.md` and an old comment no longer describe NAudio and ImGui as present.
- The version is 0.9.8.0.

## 0.9.7.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.7.0.md) for more details.

- Loading an OGG pack takes less memory: the decoder writes into one array, and at most three stems are read at once.
- A missing file in a pack folder gives its own error, and a file name in a manifest cannot leave the pack folder.
- The music output now recovers when the audio device is unplugged or changed, and no longer leaks a device when it fails to open.
- SoundFont playback: samples start after the envelope delay, a filter without resonance is flat, and preset-level address offsets are ignored.
- The editor says at startup if the folder beside the program cannot be written to.
- The version is 0.9.7.0.

## 0.9.6.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.6.0.md) for more details.

- Fixed clicks whenever the low-pass filter's cutoff changed: during cutoff sweeps and at every state change of a stem player. The filter no longer clears its memory when retuned.
- Damaged Ogg Vorbis files are now always reported as `InvalidDataException`.
- Typing with AltGr works in the editor's text boxes on Windows.
- A `null` colour list in `editor.json` no longer crashes the editor, and a damaged project from before schema 5 is reported as damaged instead of crashing.
- The version is 0.9.6.0.

## 0.9.5.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.5.0.md) for more details.

- Game packs exported as OGG now play in games. `StemPlayer` reads WAV or OGG stems and break, and the generated `SoundtrackSetup.cs` (now also written for OGG packs) decodes OGG stingers through the new `PackSounds.Load`. OGG is decoded when the pack loads, which takes longer than WAV; the decoded music takes the same memory.
- New `PackAudio` (Runtime) reads a pack's audio file. The Ogg Vorbis reader moved from `SHVLCHCK.Soundtrack.Export` to `SHVLCHCK.Soundtrack.Audio`. No new libraries.
- The version is 0.9.5.0.

## 0.9.4.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.4.0.md) for more details.

- Dear ImGui and Hexa.NET.ImGui are gone. The editor now draws its own interface with code in `src/SHVLCHCK.Soundtrack.Editor/Ui/`: a TrueType reader and glyph atlas for the embedded Roboto fonts, a draw list, an immediate-mode layer (windows, child areas, tables, tabs, combos, popups, tooltips, sliders, text boxes with undo and clipboard, keyboard navigation) and a MonoGame renderer. The layout matches the old one to within a pixel or two.
- The text is not hinted, so letters are a little softer than before, and a line can wrap one word earlier or later. Everything else looks and works as it did, including the black and white theme, the 1080 wide interface, sharp text on a Retina Mac and the Command key on macOS.
- Games and packs are not affected. The editor no longer ships `cimgui`.
- The old `spikes/UiSpike` program, which needed ImGui, is removed.
- The version is 0.9.4.0.

## 0.9.3.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.3.0.md) for more details.

- NVorbis is gone. `SHVLCHCK.Soundtrack.Export` has its own Ogg Vorbis reader, `OggVorbisDecoder`, written from the Vorbis I specification. It matches NVorbis to rounding error on every file of a full game pack. The export tests use it.
- The version is 0.9.3.0.

## 0.9.2.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.2.0.md) for more details.

- NAudio is gone. The engine now has its own MIDI file reader and writer, filter, reverb, echo, chorus and SoundFont player, written from the file format specifications. Songs in the five synthesised styles sound the same as before, and MIDI files are written byte for byte as before.
- SoundFont styles are played by the new SoundFont player. Their loudness and tone match the old one to within about 2 dB on the one-sample test font, but they have not yet been heard with a full General MIDI SoundFont. The reverb now uses the song's room size, and a layer that starts muted stays muted.
- Games using a pack no longer need `NAudio.*.dll`; the pack's README says so.
- A plan for replacing the other libraries is in `docs/dev/OWN-CODE-PLAN.md`.
- The version is 0.9.2.0.

## 0.9.1.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.1.0.md) for more details.

- The published project schema now matches what the editor saves: seven parts in a section, and any combination of the nine remixes in `remix`. Before, it rejected every saved project.
- A project now saves all three versions of every stinger, so later changes to the built-in tunes cannot alter an old song.
- The project format is schema 5. Schema 1 to 4 projects still open, with the built-in stinger versions added to any cue that still has its original tune, and are saved as schema 5.
- The version is 0.9.1.0.

## 0.9.0.0 (2026-12-25)

> Please see the [release notes](rn/rn0.9.0.0.md) for more details.

- Two more song sections. C is eight bars with its own chords and tune, and the Break is four quiet bars of harmony and light percussion. The song now plays A, B, A, C and repeats. The Break plays only from its button on the SONG tab or when the game asks for it, then A follows. A and B keep the same notes for the same seed.
- The loop, the waveform, WAV and game pack loops and MIDI export include C, and MIDI export marks all six sections.
- Game packs hold the Break as `break.wav` or `break.ogg`, listed in the manifest. `StemPlayer.PlayBreak()` plays it on the next bar and returns to A, and the pack's README and `SoundtrackSetup.cs` cover it.
- Projects saved before this get C from B and a Break from A when opened.
- Bar locks cover the first ten bars of each section.
- Two more parts, so a song has seven: a **Pad** (long chords held under everything) and a **Counter-melody** (a second, quieter tune that answers the melody). Every genre has pad voicings and counter-melody rhythms, and every style has a sound for each. The existing five parts keep the same notes for the same seed.
- The mixer, equalizer, layers, game states, locks, EDIT tab, game pack stems (`pad` and `countermelody`) and MIDI export all include them. The Pad joins at intensity 0.10 and the Counter-melody at 0.55. The Counter-melody is silent in the Break, and the Low health state mutes it with the Melody.
- Projects saved before this open with empty Pad and Counter-melody parts, with the sound and mixer strip of their style. Vary the song to write them.
- Five more remixes on the MOOD tab: **Faster**, **Happier**, **Half-time**, **Swing** and **Muffled**. Faster and Slower turn each other off, as do Happier and Sadder; the rest combine freely. They change only how the song is played, so the notes stay as written. Projects saved before this are unchanged.
- On STATES the stinger buttons wrap four to a row, so none is cut off at the edge of its column.
- Five more game states: **Safe** (harmony and melody, for towns and save rooms), **Stealth** (bass and light percussion, no melody), **Chase** (drums, bass, harmony and percussion at full intensity, no melody), **Boss** (every part, counter-melody included) and **Paused** (quiet, muffled harmony and bass for menus). They are also in the game library and in exported game packs, and `SoundtrackSetup.cs` gets a method for each. Combat now leaves the Counter-melody out, so Boss sounds bigger; the Pad plays in Combat and Boss, and stays out of the other new states.
- The game simulator has five more checkboxes: Boss fight, Being chased, Sneaking, In a safe place and Game paused. When several are ticked the first match wins, in the order Paused, Low health, Boss, Chase, Combat, Stealth, Safe, Exploration, and the simulator shows which state won and why.
- On STATES the state buttons wrap three to a row. The five new states have no keyboard shortcut; F1 to F3 are unchanged.
- Every stinger has three versions, so a cue heard again and again does not sound the same each time. The first is the original tune; the other two are built in. A game still asks for a stinger by name, and the player never plays the same version of it twice in a row. In the editor, clicking a stinger button again plays the next version.
- Two more stingers: **Failure** (a wrong answer, a locked door or a failed quest) and **Reinforcements** (allies or a power-up arriving in the middle of a fight). On STATES the stinger buttons still wrap four to a row.
- Game packs hold every version of every stinger, 45 files instead of 13, and the manifest lists them in `stingerVersions`. `SoundtrackSetup.cs` plays a different version each time, and `PlayStinger(name, version)` plays a particular one. Projects saved before this get the two new cues when opened.
- Fixed three bugs: a cut-off MIDI file or SoundFont is now reported as unreadable instead of an end-of-stream error, and saving no longer says "Save failed" when a custom autosave folder does not exist.
- The version has four numbers. The editor window title and a pack's README show all four. NuGet drops a trailing zero, so the packages are 0.9.0.

## 0.4.0 (2026-12-24)

> Please see the [release notes](rn/rn0.4.0.md) for more details.

- Project schema 4 saves instrument settings, arrangement snapshots, game states, layer thresholds and stinger definitions. Older projects remain readable and are migrated on save.
- Schema 4 rejects unknown fields and invalid project data with field-specific errors.
- Live playback and exported packs use project settings; manifest version 1 remains compatible with existing packs.
- Added the project JSON schema and frozen 0.3.6 regression fixtures.
- The default projects folder is now `Project`, made at startup. The Project tab's heading reads PROJECT instead of FILE.
- Save starts in `Project/<name>/`, and asks before creating it when it is missing. The folder of the project last saved or opened is the default for its audio, game pack and MIDI exports and for the MIDI and SoundFont pickers, unless Options sets a folder.
- Added the Ambient, Horror, Synthwave and Orchestral genres, the Soft pads, Retro synth and Handheld styles, and one preset for each new genre. Existing seeds compose the same songs.
- On EDIT, tick several parts to see their notes together, each in its own color. Clicks add or remove notes in the part ticked last.
- Fixed: exporting a single song from FILES always wrote WAV. It now follows the WAV or OGG choice, and the button reads Export WAV or Export OGG.

## 0.3.6 (2026-12-18)

> Please see the [release notes](rn/rn0.3.6.md) for more details.

- The editor starts on macOS when published as a single file: its SDL, OpenAL and ImGui libraries are loaded at startup, as they already were on Windows.
- More unit tests for the core, runtime, export, editor and MonoGame projects.

## 0.3.5 (2026-12-18)

> Please see the [release notes](rn/rn0.3.5.md) for more details.

- On EQUALIZER the dots are the setting and the curve passes through them, as on a graphic equalizer: drag a curve and the dot nearest where you picked it up follows the pointer while the others stay put. The curve is smooth between the dots.
- The equalizer's bands are wide bells, so neighbouring bands blend into one smooth shape, and the dB labels sit on their grid lines.

## 0.3.4 (2026-12-18)

> Please see the [release notes](rn/rn0.3.4.md) for more details.

- The recovery copy of unsaved work is kept in an `autosave` folder beside the program (moved there from `config`), and Options can change it like the other folders.
- On EQUALIZER, drag any curve up or down at any point, not just its dots.
- An exported `.sndtrk` game pack also holds a `README.md` with setup steps for MonoGame (including how to get the runtime libraries) and a `SoundtrackSetup.cs` written for that pack, using its own states and stinger names.
- A whole-song waveform under the live waveform on SONG is drawn when the song plays and again when the song changes, with a white box showing where the live waveform is. The live waveform is back to its earlier height.

## 0.3.3 (2026-12-18)

> Please see the [release notes](rn/rn0.3.3.md) for more details.

- The PROJECT tab keeps its width when there is unsaved work, and shows a white dot in place of the `*`.
- Defaults that were in the code are in `config/editor.json`, which the editor writes on first run: folder names, window and text sizes, timings, the starting song and the part colors.

## 0.3.2 (2026-12-18)

> Please see the [release notes](rn/rn0.3.2.md) for more details.

- The seed on the bottom strip also shows the genre, style, key and tempo, as far as they fit.
- On EQUALIZER, drag the dots on the response curve to change the bands, and tick SHOW to draw several parts' curves together.
- The live waveform on SONG is twice as tall.
- Each part has its own color everywhere it appears: drums red, bass yellow, harmony blue, melody green, percussion orange. The master is white.

## 0.3.1 (2026-12-18)

> Please see the [release notes](rn/rn0.3.1.md) for more details.

- The bottom strip has three parts on every tab: the seed (or, on PROJECT, the saved and loaded messages) on the left, the play, stop and end buttons in the middle, and the section, bar and beat on the right.
- Tempo and Octave moved from SONG to MIXER.
- The four beat lights are round: red on the beat that is playing, white on the others, and white rings on black when nothing is playing.

## 0.3.0 (2026-12-18)

> Please see the [release notes](rn/rn0.3.0.md) for more details.

- Tabs reorganized: PROJECT, SONG, MIXER, EQUALIZER, MOOD, STATES, EDIT and FILES. Template, Genre and Style are on SONG; the SoundFont loader is on FILES; game states, stingers and the simulator are on STATES; NOTES is now EDIT; the waveform is on FILES.
- New five-band equalizer for each part and for the whole mix, stored in the project and used by the editor, exports and game packs.
- New live waveform on SONG. Play, stop and end buttons are in the bottom strip on every tab, and on PROJECT the strip shows what has just been saved or loaded.
- FILES is two columns, shows where each export goes and has Open folder buttons. Help explains the tab you are on. Headings match the PROJECT tab.

## 0.2.3 (2026-12-18)

> Please see the [release notes](rn/rn0.2.3.md) for more details.

- New tab line (PROJECT, SOUND, SONG, SOUND/MIXER, MOOD/REMIX, NOTES, FILES) with Notifications, Options and Help as icon buttons in the upper right; a PROJECT tab with name, version, author, website, description, notes and notices; black and white is the only color scheme; the editor is never wider than 1080 and the window cannot be narrower.
- Projects are indented JSON in `.SHVLCHCK_SNDTRK_project` files, and game packs are compressed into `.sndtrk` files. The program makes `config`, `projects`, `soundtracks`, `sndtrk` and `midi` folders beside it, and Options can change every one except `config`.
- Fonts and the app icon are inside the program; text boxes paste from the system clipboard on every platform.

## 0.2.2 (2026-12-18)

> Please see the [release notes](rn/rn0.2.2.md) for more details.

- Portable: settings, recovery file and default projects live in `Data` and `Projects` beside the program. Source file headers read `// SHVLCHCK_SNDTRKEDTR`. The manual is updated for the new name and folders.

## 0.2.1 (2026-12-18)

> Please see the [release notes](rn/rn0.2.1.md) for more details.

- The product is now called SHVLCHCK Soundtrack Editor (SHVLCHCK_SNDTRKEDTR), in the window title, top bar, README and package readme.

## 0.2.0 (2026-12-16)

> Please see the [release notes](rn/rn0.2.0.md) for more details.

- Added the user manual (`docs/man`).

## 0.1.7

> Please see the [release notes](rn/rn0.1.7.md) for more details.

- Editor UI polish: Roboto font, progress buttons, macOS clipboard and Retina fixes, native file dialogs. Versions 0.1.1 to 0.1.7 are described together.

## 0.1.0 (2026-12-16)

> Please see the [release notes](rn/rn0.1.0.md) for more details.

- First release: composing, adaptive playback, editing, export and runtime packages (phases 0 to 6).

***

❰ [Back to repository main page](../README.md)

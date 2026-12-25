# 4. Projects and exports

[Manual contents](README.md) · [Previous](03-sound-and-adaptation.md) · [Next: Game integration](05-game-integration.md)

## Folders and data

The program makes these folders beside itself when it starts, so the editor can be carried between
machines. Nothing is written to the user profile.

| Folder | What goes there |
| --- | --- |
| `config` | `settings.json` and `editor.json`. This folder cannot be moved |
| `autosave` | The recovery copy of unsaved work, `autosave.SHVLCHCK_SNDTRK_project` |
| `Project` | Saved projects. Save and Load open here; each project can have its own folder inside, which is where its audio, game packs, MIDI and SoundFont choices start |
| `soundtracks` | Exported WAV or OGG files |
| `sndtrk` | Exported game packs, one `.sndtrk` file each |
| `midi` | Exported MIDI files |

In **Options** (gear icon), under **Folders**, change the folder for projects, exported audio, game
packs, MIDI files or the recovery copy, either by typing a directory or using Browse. **Default** goes back to the
folder beside the program. A folder you choose is made the first time something is saved in it.

A project is a `.SHVLCHCK_SNDTRK_project` file: indented JSON that can be read and edited by hand.
It holds `schemaVersion` (currently 5) and the project. The project stores its NAME, VERSION,
AUTHOR, WEBSITE, DESCRIPTION, NOTES and NOTICES, the song (including generator version and actual
notes), base tempo, octave, style, mix (including each part's equalizer and the master equalizer), SoundFont path, mood, remixes and locks. Its SoundFont is
external. Schema 5 also saves the instrument patches and SoundFont program numbers, the arrangement snapshot when needed, named game states, layer thresholds and all fifteen stinger definitions, each with its second and third version in `alternates`, so a later change to the built-in tunes cannot alter an old song. Older projects acquire the original defaults when opened (a schema 4 cue that still has the original tune gets the built-in versions; an edited one keeps only its own) and become schema 5 when saved. Playback state, transient intensity, UI preferences and undo history are not stored in
the project. Files from earlier versions, a `.shvlproj` zip holding `project.json`, still open;
they are saved with the new extension.

The [JSON schema](../schema/project.schema.json) describes canonical field names. Schema 5 rejects unknown fields, including misspellings, and checks values; older schema versions still ignore unknown fields. Keep a backup before editing JSON.
Instrument settings, custom states, thresholds and stinger definitions can be edited in JSON and loaded into the editor; there are no new on-screen editing controls for them. A matching arrangement snapshot is reused even when the arranger changes. Editing the source song, mood or remix invalidates the snapshot; the next save records the newly arranged result.

## Create, save and reopen

1. Make a change to the theme; the **Unsaved changes** text appears in the Project row.
2. Enter a descriptive name, such as `dungeon-combat-v01`.
3. On **PROJECT**, click **SAVE** or use the save shortcut. Choose a filename and location in the
   operating system's dialog.
4. Confirm the success message. SAVE is disabled when there are no project changes.
5. To start over, click **NEW**, left of the file name. It makes a new project from the defaults in the config file and clears the file name.
   If the project has unsaved changes it asks first: **Save and start new** saves it and then starts the new one (if the save is cancelled
   or fails, the project stays open), **Start new** discards the changes, **Keep working** goes back. Saved projects are never changed.
6. To reopen, click **LOAD** and select the saved `.SHVLCHCK_SNDTRK_project` (or an older `.shvlproj`).

Every Save opens a location dialog; the project name is a suggested filename, not an
automatic link to the previously saved path. If the native dialog is unavailable, Save
falls back to the configured projects folder; Load offers a list of files there.

**Important:** save work before loading another project, replacing a template or importing
MIDI. Loading resets undo/redo history. Saving to an existing filename replaces that file;
use versioned names to preserve alternate mixes. Exports also use predictable names and
may overwrite earlier output without a separate confirmation.

### Undo and redo

Use the curved arrow buttons or keyboard shortcuts after edits. Consecutive slider edits
with the same history label may be grouped into one undo step. A new edit after Undo
clears the redo history. Loading a file resets both stacks. Undo/redo is not a backup
system; save separate versions for large changes.

## Recover unsaved work

The editor checks for autosave data approximately every five seconds and on normal
unload. A separate recovery copy is written to the `autosave` folder beside the program, not the
ordinary project folder. On a later launch, **Unsaved work** offers:

- **Listen:** preview the recovery theme without opening it (synth fallback for Realistic).
- **Recover:** open the saved recovery copy; save it immediately under a useful filename.
- **Discard:** permanently delete that recovery copy. Do not use this if you might need it.

The `autosave` folder beside the program contains `autosave.SHVLCHCK_SNDTRK_project`, and the `config` folder contains `settings.json` and `editor.json`.
Nothing is written to the user profile. It is not a rolling history of all edits.
If you upgraded from an earlier version, the first launch renames the 0.2.2 `Data` and `Projects`
folders to `config` and `projects`, copies an old `LocalAppData/SHVLCHCK/SoundtrackEngine` folder
into `config`, and moves an old `Documents/SHVLCHCK Soundtrack Engine` projects folder to
`projects`. An `autosave.shvlproj` left by an earlier version is renamed so it can still be recovered. From 0.3.3 the recovery copy is in `autosave`; a copy left in `config` by an earlier version is moved there on the first start.
Keep a backup of project files and licensed SoundFonts; a crash just before autosave can
lose recent edits.

The loader supports older schemas 1–3, sets defaults for the first schema and rejects
future versions. Keep the original when migrating or diagnosing a damaged archive.

## Export a WAV or OGG mix

1. Set the desired game state on **STATES**, for example Exploration.
2. Confirm the composition, tempo, octave, style and mixer.
3. Open **FILES** and choose WAV or OGG, then click **Export WAV** or **Export OGG** (the button follows the choice). Under the button the editor shows the folder it saves to, with an **Open folder** button.
4. Locate both files in the `soundtracks` folder (or the exported-audio folder set in Options).

For example, Adventure seed 1 in Chiptune/Exploration generates:
```text
adventure-1-chiptune-exploration.wav
adventure-1-chiptune-exploration-loop.wav
```

With OGG chosen the files are `adventure-1-chiptune-exploration.ogg` and `adventure-1-chiptune-exploration-loop.ogg`.

The full WAV is the intro followed by **two passes** of A/B, with loop metadata pointing
to the second pass. This lets release and effect tails come from the first pass. The
`-loop.wav` file is that second pass alone, ready for continuous repetition. Neither
includes the outro. WAV files are 48 kHz, stereo, 16-bit PCM. OGG files are Ogg Vorbis, with the
loop points stored as `LOOPSTART` and `LOOPLENGTH` tags. Both land in the same audio folder.
OGG is lossy but much smaller. The engine's stem player reads both, so OGG works for game packs too.

A host that ignores embedded loop points will play the full file once or repeat from its
beginning, including the intro. Use the loop-only file for simple looping or configure
the host to loop at the exact sample-frame interval. Do not place a crossfade over a
properly prepared loop without checking its seam.

## Export a game pack

1. Open **Files**.
2. Select **WAV** (lossless PCM; loads fastest) or
   **OGG** (compressed Ogg Vorbis, far smaller; the game library decodes it while the pack loads).
3. Click **Export game pack...**. A panel opens where you choose what goes in the pack (see below).
4. Click **Export** in the panel, then wait for the background job's status message; keep the editor open.
5. Find the resulting file in the `sndtrk` folder (or the game-pack folder set in Options).
   It is named after the project: the NAME on the PROJECT tab, or, if that is empty, the
   theme, such as `adventure-1-chiptune.sndtrk`.

The editor builds the pack in a folder with the project's name, compresses that folder into the
`.sndtrk` file (a zip), and removes the working folder. Unzip a `.sndtrk` to see the layout, or
let the runtime read it directly (see [game integration](05-game-integration.md)).

### Choose what goes in the pack

A pack with everything is large: about 320 to 450 MB per song in WAV, about 24 MB in OGG. A game that
needs only a main theme does not need all of it, so the panel lets you tick what to export. It opens
with everything ticked, and keeps your choices until you change them or press **Include all components**.

| Group | Choices |
| --- | --- |
| Music: one mix for each game state | The mix of each state of the project |
| Music: one stem for each part | Drums, bass, harmony, melody, percussion, pad, counter-melody |
| Stingers | Each of the 15 stingers, with all three versions |
| Also | Outro, break, the MIDI file and the C# file (`SoundtrackSetup.cs`) |

**Include all components** ticks everything. **Include nothing** clears every tick, so you can tick only
what the game needs. The panel shows about how big the pack will be, and a tooltip on each choice shows its own size.
The size is close for WAV and a rough estimate for OGG. **Export** is off while nothing is ticked.
**Export all saved projects** always writes every component.

Leaving out the C# file gives a pack that is still played by `StemPlayer`; its `README.md` then shows the few lines to write yourself.
`manifest.json` names the file in `setup`, or `not-included-in-game-pack`. The README is always written.

Exports of audio (WAV or OGG), game packs (also a batch) and MIDI run in the background. A bar under the button fills as the export goes,
with what it is doing, such as "Rendering the combat mix (3 of 14)". The export buttons wait until it is done.

A component that is left out is still named in manifest.json, with 
ot-included-in-game-pack where its
file name would be, so a game can tell \
Example WAV pack layout, inside the archive:
```text
adventure-1-chiptune/
  manifest.json
  song.mid
  outro.wav
  break.wav
  states/
    exploration.wav
    combat.wav
    low-health.wav
  stems/
    drums.wav
    bass.wav
    harmony.wav
    melody.wav
    percussion.wav
    pad.wav
    countermelody.wav
  stingers/
    victory.wav
    levelup.wav
    gameover.wav
    itemget.wav
    questcomplete.wav
    danger.wav
    bossappears.wav
    discovery.wav
    checkpoint.wav
    playerdeath.wav
    lowtime.wav
    puzzlesolved.wav
    areaentered.wav
    failure.wav
    reinforcements.wav
    victory-2.wav       (and victory-3.wav; every stinger has three versions)
    ...
```

OGG packs use `.ogg` instead of `.wav` for audio. The MIDI and JSON filenames stay the same.

| Component | Purpose |
| --- | --- |
| State mixes | Whole arranged theme in each built-in game state, with loop points |
| Stems | Role-isolated, synchronized theme audio, with project mix/effects; all roles enabled for export |
| Stingers | Individual recorded cues in the key of the exported theme, three versions of each (45 files), listed in the manifest as `stingerVersions`; `stingers` still names the first version of each |
| Outro | Separate musical ending with time for audio tails |
| Break | Four quiet bars with their tail, to play once on request and then return to A |
| MIDI | Note data for all six sections (Intro, A, B, C, Break, Outro), marked with section names |
| Manifest | Version, BPM, sample rate, loop bounds, relative filenames (or 
ot-included-in-game-pack for a component left out) and ownership notice |

Review mute/solo settings before export: the stem renderer solos one role at a time,
but other mix choices such as mute and role volume still affect exported audio.
The sum of stems is not guaranteed to be sample-identical to the full mix because
processing (including clipping and the master's filter) differs.

### Loop metadata

The full exported audio and the repeat interval are different:

```mermaid
flowchart LR
    I[Intro] --> P1[First A/B pass] --> P2[Second A/B pass]
    P2 -->|Repeat to start of second pass| P2
    P2 -.->|Loop-only file contains this pass| L[Loop-only WAV]
```

The manifest format is currently version 1 and expresses loop start and end in sample
frames (end exclusive), not seconds or interleaved sample indices. The WAV writer stores
loop data in the `smpl` chunk. OGG includes `LOOPSTART` and `LOOPLENGTH` comments.

For example, at 120 BPM, 48 kHz, a generated two-bar intro lasts four seconds and
a 16-bar A/B pass lasts 32 seconds. The full file lasts approximately 68 seconds;
the loop starts at about 36 seconds (1,728,000 frames) and ends at about 68 seconds
(3,264,000 frames). Use the actual manifest values for playback rather than these
example values or a rounded displayed length. All playback libraries do not honor
the same embedded tags; verify the target decoder and loop seam.

## Batch export

1. Ensure every project to export is saved directly in the projects folder;
   nested folders are not searched.
2. Open **Files**, select WAV or OGG and click **Export all saved projects**.
3. The editor makes a `<project NAME or file name>.sndtrk` file in the game-pack folder for each
   saved project. It does not include unsaved work in this batch.
4. Wait for the reported exported count and any failure details. Keep the editor open.
   Correct failed paths or unreadable project/SoundFont files and retry as necessary.

Pack jobs run one at a time in the background. The other single-file actions and the
waveform may take time on the UI thread.

## MIDI export and import

MIDI stores musical events, not recorded audio, effects, mixer levels or SoundFont samples.

### Export

1. Open **Files**, click **Export MIDI**.
2. Find `<genre>-<seed>-<style>.mid` in the `midi` folder (or the MIDI folder set in Options).
3. Open the file in a MIDI-compatible DAW to edit or render with its own instruments.

The exported MIDI is based on the arranged notes and playing tempo; it includes tracks
named for the roles and Intro, A, B, Outro, End markers. Playback-only octave/mixer and
audio effects are not baked into MIDI.

### Import

1. Save the current project.
2. On **Files**, click **Browse...** in the MIDI row or paste an absolute `.mid` path.
3. Click **Import**. The composition is replaced, tempo is taken from the import,
   mood/remixes and locks are reset; current style, mix and octave remain.
4. Open **EDIT** and check each role. Adjust sound and save a new project.

Import treats music as 4/4 and uses the first tempo (or 120 BPM if omitted); it estimates
key and chords. It uses named role tracks when recognizable, identifies channel 10
drums, and otherwise assigns pitched groups by register (lowest bass, highest melody,
others harmony). Drum pitches map to the supported kit. With matching engine markers it
reconstructs section boundaries; without them, the imported music is used for A, B and C,
with the first/last bar used as intro/outro, and the break made from the first bars of A. A file with only the older four markers gets C from B and a break from A. The import limits a section to 256 bars
and does not support SMPTE/frame-timed MIDI, empty MIDI, arbitrary tempo maps or full DAW
round-tripping. Inspect the result, since automatic role assignment and key estimates can
differ from the original author's intent.

## Backup and ownership

Keep project files, exported assets, SoundFonts (where their licenses permit), their
license notices and the exact engine version used for production. A MIDI or WAV file is
not a replacement for an editable project.

The authors claim no rights in the music you create with SHVLCHCK Soundtrack Editor and request
no royalties or attribution for it. Imported MIDI, samples and SoundFonts retain their
licenses. Ensure you have rights to use and distribute them. The engine code is Apache
2.0 licensed; see the repository license and third-party notices when distributing code
or dependencies. The ownership notice is not a guarantee of copyright protection for
machine-generated output in every jurisdiction.

Source references: [project format](../../src/SHVLCHCK.Soundtrack.Core/ProjectFile.cs),
[editor file actions](../../src/SHVLCHCK.Soundtrack.Editor/EditorModel.cs),
[WAV export](../../src/SHVLCHCK.Soundtrack.Export/WavExporter.cs),
[pack exporter](../../src/SHVLCHCK.Soundtrack.Export/GamePack.cs),
[manifest](../../src/SHVLCHCK.Soundtrack.Runtime/PackManifest.cs),
[MIDI import/export](../../src/SHVLCHCK.Soundtrack.Export/MidiFiles.cs).

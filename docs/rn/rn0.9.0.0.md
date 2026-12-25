❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.0.0

# SHVLCHCK Soundtrack Editor 0.9.0.0: release notes

## About this release

Songs now have two more sections, C and Break, so a theme lasts longer before it repeats and has a calm moment to drop into, and two more parts, a Pad and a Counter-melody, that fill out the sound and give games more layers to fade in. The version number now has four parts.

## Source code

### Added

- Section C: eight bars with their own chords (a third progression from the genre) and their own tune, for contrast after A and B.
- Section Break: four quiet bars with no drums or melody, a held bass note in each bar, and the harmony and percussion a little softer. It ends on the dominant chord, so it leads back to A.
- The song plays A, B, A, C and repeats. The Break is not in the loop. It plays when its button on the SONG tab is pressed or when a game calls `GoTo(SectionKind.Break)`, and A follows it.
- The EDIT tab and the SONG tab list C and Break. Variations keep the chords of both, and the Break stays quiet.
- Game packs include the Break as `break.wav` or `break.ogg`, with `break` and `breakFrames` in the manifest (manifest version 1 is unchanged; older packs have neither). `StemPlayer.HasBreak` and `StemPlayer.PlayBreak(onBar)` play it: the loop fades out over about ten milliseconds, the break plays, and the music returns to the start of A while the break's tail rings on. The pack's README and `SoundtrackSetup.cs` (`PlayBreak()`) cover it.
- `PlayerStatus.LoopStep` and `SongRenderer.LoopStep` say where the loop of A, B, A and C has got to, which tells the two A sections apart. The waveform's position line uses it.
- `Song.Order`, `Song.Loop`, `Song.LoopLengthTicks` and `Song.LoopOffset`.
- Part Pad: long chords held under everything, one chord for a bar, or for up to two bars when a chord comes round again (four in Ambient). Each genre has its own voicings, and a pad sound and General MIDI program.
- Part Counter-melody: a second, quieter tune that answers the melody. It plays rhythms of the genre's own, a third or more below whatever the melody is doing, on chord tones at the strong beats. It is silent in the Break.
- The mixer, equalizer, layers, EDIT tab, locks and game states list both parts, in their own colors (pad purple, counter-melody pink). The Pad joins at intensity 0.10 and the Counter-melody at 0.55. A state can mute either one.
- Game packs hold `stems/pad` and `stems/countermelody`, and MIDI export writes a track for each on channels 6 and 7.
- Five remixes on the MOOD tab, shown in two rows of checkboxes: Faster (tempo x1.25), Happier (tempo x1.1, major, melody up an octave), Half-time (drums at half speed at the same tempo: the first two beats of each bar are stretched over the bar, so the snare moves to beat 3), Swing (off-beat eighths delayed by a sixth of a beat, every part but the Pad) and Muffled (cutoff at 1,200 Hz). Faster and Slower turn each other off, as do Happier and Sadder; a project file holding both of a pair plays neither. The rest combine freely. The notes in the project are never changed.
- `Remix.Faster`, `Remix.Happier`, `Remix.HalfTime`, `Remix.Swing` and `Remix.Muffled`. The project schema accepts them in `remix`. `Arranger.Version` is still 1: existing remixes come out as before.
- `Role.Pad`, `Role.CounterMelody`, `Role.Label()`, the `Pad` and `CounterMelody` channels of `Mix` and of the style, the `Pad` and `CounterMelody` patches and programs of `InstrumentSettings`, and the `Pad` and `CounterMelody` thresholds of `LayerThresholds`.
- Five more built-in game states, beside Exploration, Combat and Low health. Safe (intensity 0.35): harmony and melody only, for towns, shops and save rooms. Stealth (0.80): bass and light percussion, no melody. Chase (1.00): drums, bass, harmony and percussion, no melody. Boss (1.00): every part, counter-melody included. Paused (0.20, 600 Hz low-pass): quiet, muffled harmony and bass, for menus. The Pad plays in Boss, and stays out of Safe, Stealth, Chase and Paused. It plays as before in Combat, Exploration and Low health.
- `GameState.Safe`, `Stealth`, `Chase`, `Boss` and `Paused`, and `StateSettings.Required`, the three names every project must keep. Game packs mix all eight states unless the caller passes its own, and `SoundtrackSetup.cs` has a method for each state in the pack (`Safe()`, `Stealth()`, `Chase()`, `Boss()` and `Paused()`).
- Three versions of every stinger. `Stingers.Versions` is 3. Version 0 is the saved definition, which is the original tune unless a project changed it; versions 1 and 2 are built in (`Stingers.Alternates`, embedded as `Stingers/<Name>.2.json` and `.3.json`) and are not saved in a project. `Stingers.Write`, `Stingers.Bars` and the new `Stingers.Definition` take a `version`. A cue whose saved definition differs from the original has one version only (`Stingers.VersionsOf`), so a changed tune is not mixed with built-in ones.
- `SoundtrackPlayer.Stinger(kind, when, version)`: without a version, the player chooses one that differs from the one it played last for that stinger (`StingerPicker`, also in the Runtime library). `MusicEvent` gains `Version`, set on a stinger event.
- Two more stingers, `StingerKind.Failure` (a wrong answer, a locked door or a failed quest) and `StingerKind.Reinforcements` (allies or a power-up arriving mid-fight), with three versions each. They come last in the enum, so the others keep their numbers. The project schema lists both in `stingerDefinitions`, and a project saved with thirteen cues gets the original definitions of the two new ones when it is opened.
- In the editor each click on a stinger button plays the next version, starting with the first, and the tooltip says which is next. The STATES tab has Failure and Reinforcements buttons; they fill the last row.
- The stinger buttons on STATES still wrap four to a row at most, and now also wrap when the next button would not fit before the simulator column. With the two new buttons the widest row (Puzzle solved, Area entered, Failure, Reinforcements) is about 497 pixels wide at the default font, and each column of the tab is a little over 500 at the 1080 minimum, so it just fits; a larger font wraps the last button to a new row.
- Game packs hold every stinger version, `stingers/<name>.wav` for the first and `stingers/<name>-2.wav` and `-3.wav` for the others, and the manifest has `stingerVersions` (name to every file, first included). `stingers` still names the first version, so older games keep working; manifest version 1 is unchanged and older packs have no `stingerVersions`. `SoundtrackSetup.cs` loads every version, plays a different one each time with `PlayStinger(name)`, and has `PlayStinger(name, version)` for a particular one.
- Game simulator checkboxes on STATES: Boss fight, Being chased, Sneaking, In a safe place and Game paused, beside Health and Enemies nearby. When several apply the first match wins, in the order Paused, Low health (health below 0.30), Boss, Chase, Combat, Stealth, Safe, then Exploration. A line under the checkboxes names the state that won and why. The rules are `StateSimulator.Choose`, which is easy to copy into a game.

### Changed

- `SectionKind` gains `C` and `Break`, and `Song` gains `C` and `Break` sections. Code that builds a `Song` by hand must pass them.
- The loop in WAV exports, game pack loops and the waveform is A, B, A, C, so a loop is 32 bars instead of 16. The loop points move to match.
- MIDI export marks six sections (Intro, A, B, C, Break, Outro). A file with only the older four markers is read with C copied from B and a Break made from the start of A.
- Bar locks cover the first ten bars of each section, down from sixteen, to fit six sections in the same saved field. Generated sections have at most eight bars. A longer section from an imported MIDI file can have its first ten bars locked; the bars after that cannot be locked, and a variation rewrites them. Saved locks from earlier projects are not converted.
- Projects saved before this open with C copied from B and a Break made from A, which you can vary. The project schema lists `c` and `break`.
- The version is 0.9.0.0. The editor window title and a pack's README show all four numbers. NuGet drops a trailing zero, so the packages are 0.9.0. The composer remains version 2: the intro, A, B and outro come out as they did for the same seed.
- A song has seven parts, not five. Code that builds a `Mix`, `Style` or `InstrumentSettings` by hand must pass the two new strips and patches. Genre files may add `padVoicings`, `padHold`, `padProgram`, `counterRhythms` and `counterProgram`; a genre without them gets plain triads and its own melody rhythms.
- The five older parts come out as they did for the same seed, because the new parts have random streams of their own. The composer remains version 2.
- Low health now mutes the Counter-melody as well as the Melody, since the Counter-melody answers the melody. Projects keep the states they saved.
- Projects saved before this open with empty Pad and Counter-melody parts and the sound and mixer strips of their style. Vary the song to write them. The project schema lists the new fields. Part locks use one bit a part, so seven fit, and bar locks are still ten bars of each of the six sections.
- In the editor the part tick boxes on EDIT sit on their own line, so seven fit a 1080-wide window.
- On STATES the stinger buttons wrap four to a row, so the last button of a row is no longer cut off at the edge of its column. The editor lays out the same at its 1080 minimum as at the default 1100 width, because content is capped at 1080.
- Combat now mutes the Counter-melody, so Boss, which plays every part, sounds bigger. Projects keep the states they saved, so only new projects and projects without saved states change. A project that saved only the original three states still offers the five new ones with their defaults; validation still requires only `exploration`, `combat` and `low health`.
- A game pack's state mixes go from three to eight, so a pack is bigger and takes longer to export. For one song (seed 1, WAV, Release build) the pack grew from 272 MB to 402 MB (about 26 MB a mix) and export went from 26 to 37 seconds. Pass `states` to `GamePack.Export` to export fewer.
- On STATES the state buttons wrap three to a row (they no longer fit one row), and the simulator column is taller, so the Layers list may scroll in a short window. The five new states have no shortcut; F1 to F3 are unchanged.

### Fixed

- Opening a MIDI file or a SoundFont that is cut off now says the file is not readable (`InvalidDataException`) instead of an end-of-stream error. Real read errors, such as a missing or locked file, are reported as before.
- Saving no longer says "Save failed" when a custom autosave folder does not exist. The project was saved; only the removal of the recovery copy failed.

## Known issues

- The 32 new stinger tunes have been tested (in key, inside their bars, all different) but not heard on screen. They are first guesses, so listen to each version of each stinger in a few genres. The STATES layout with the two new buttons was worked out from the font's measurements and not looked at on screen.
- The built-in versions are not saved in a project and follow the cue's saved first version only while that is the original; once a cue's saved definition is edited it has one version.
- A game pack is bigger and slower to export: the 45 stinger files are about 36 MB of a 447 MB pack (seed 1, WAV, Release build), where the 13 first versions are about 12 MB, and the whole export took 39.5 seconds against the 37 measured before. Stingers cannot be left out of a pack.
- The new sections, the pack break, the Pad and the Counter-melody have been tested but not heard on screen. The new synth sounds and genre patterns are first guesses, so expect to tune them by ear. Listen to the Break and to C in a few genres.
- The five new remixes have been tested but not heard on screen. Half-time drops the second half of each bar's drum notes, so fills are lost, and Swing only moves off-beat eighths, not sixteenths. Listen to both in a few genres.
- The five new states have been tested but not heard on screen. Their intensities, cutoffs and muted parts are first guesses (Stealth keeps only bass and percussion, Paused only bass and harmony), so expect to tune them by ear. Whether the Pad should play in each new state was not decided; it plays in Boss only.
- The break in a pack is one mix with all its layers on. The game state's muting and intensity do not change it.
- Releases 0.5.0 to 0.8.x do not exist; the version jumps from 0.4.0.
- Existing issues listed in earlier releases are not addressed by this release.

## Manual verification

- Tick Pad and Counter-melody on EDIT, listen to each alone (solo them on MIXER) in Ambient, Horror and Orchestral, and check the pad is held and the counter-melody answers the tune.

- On MOOD, try each new remix alone and with others, check Faster and Slower (and Happier and Sadder) switch each other off, and check the checkboxes fit at the minimum window width of 1080.
- Press A, B, C and Break on the SONG tab and check the song plays A, B, A, C and that the Break leads back to A.
- On EDIT, view C and Break, add a note, vary the song and check the Break stays quiet.
- Export WAV and check the loop is A, B, A, C; export a game pack in WAV and OGG and check `break` is in the folder and the manifest.
- In a game using the pack's `SoundtrackSetup.cs`, call `PlayBreak()` and check the break plays on the next bar and A starts afterwards.
- Export MIDI, import it again and check all six sections come back.
- Open a project saved by 0.4.0 and check it opens.
- On STATES, click each of the eight states and listen. Safe should be warm and sparse, Stealth tense with no tune, Chase driving with no tune, Boss fuller than Combat, and Paused quiet and muffled.
- In the simulator, tick Boss fight, Being chased, Sneaking, In a safe place and Game paused in turn and together, and check the line under them names the state in the order Paused, Low health, Boss, Chase, Combat, Stealth, Safe, Exploration.
- Check the STATES tab at the minimum window width of 1080: all eight state buttons and the five checkboxes are visible and not cut off.
- On STATES, click each stinger button three times and check each click plays a different version and the fourth plays the first again; check Failure and Reinforcements are visible at the minimum window width of 1080. In a game using `SoundtrackSetup.cs`, call a stinger many times and check the same version never plays twice in a row.
- Export a game pack and check `states/` holds eight mixes and that `SoundtrackSetup.cs` has a method for each.

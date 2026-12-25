❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.4.0

# SHVLCHCK Soundtrack Editor 0.4.0: release notes

## About this release

Project schema 4 makes the sound and adaptive settings of a saved project independent of later changes to the built-in defaults.

## Source code

### Added

- Saved instrument patches and SoundFont programs, fingerprinted arrangement snapshots, named game states, role thresholds and all thirteen stinger definitions.
- A [project JSON schema](../schema/project.schema.json), with strict schema 4 field checks and regression fixtures from 0.3.6.
- Game packs can carry project state settings without changing manifest version 1.
- Per-project folders: Save starts in `Project/<name>/` and asks before creating it. Audio, game packs, MIDI and SoundFont choices start in the folder of the project last saved or opened, unless Options sets a folder.
- The Ambient, Horror, Synthwave and Orchestral genres, the Soft pads, Retro synth and Handheld styles, and one preset for each new genre. They are added to the end of the catalog, so existing seeds compose the same songs.
- On the EDIT tab the parts are checkboxes. Tick several to see their notes together on the grid, each in its own color. The part ticked last is drawn solid and is the one that clicks add notes to or remove notes from. One part always stays shown.

### Changed

- Older project schemas migrate on open and are saved as schema 4. Existing game packs remain readable.
- Editor and runtime playback use the saved project settings. Customize states, thresholds and stingers by editing JSON.
- The default projects folder is now `Project`, and the Project tab heading reads PROJECT instead of FILE.
- Export WAV on FILES follows the WAV or OGG choice and the button is named after it. Before, it always wrote WAV; only game packs honored OGG. The full and loop files both get loop points, and land in the project's folder like WAV.
- Version is 0.4.0. The composer remains version 2.

## Known issues

- The new data fields are not edited through dedicated editor controls.
- A SoundFont is still external and referenced by its file path.
- Existing issues listed in earlier releases are not addressed by this format change.

## Manual verification

- Open a 0.3.6 project and compare it by ear.
- Change style, mood and states, then save and reopen.
- Play each stinger; export WAV, OGG and a game pack.
- Save a new project and accept the folder prompt; export WAV, a game pack and MIDI and check they land in its folder.
- On EDIT, tick two or more parts, check each shows in its color, and that a click changes only the part ticked last.
- Run the sample game and verify state changes and cues.

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.4.0

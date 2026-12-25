❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.4.0

# SHVLCHCK Soundtrack Editor 0.4.0: release notes

## About this release

Project schema 4 makes the sound and adaptive settings of a saved project independent of later changes to the built-in defaults.

## Source code

### Added

- Saved instrument patches and SoundFont programs, fingerprinted arrangement snapshots, named game states, role thresholds and all thirteen stinger definitions.
- A [project JSON schema](../schema/project.schema.json), with strict schema 4 field checks and regression fixtures from 0.3.6.
- Game packs can carry project state settings without changing manifest version 1.

### Changed

- Older project schemas migrate on open and are saved as schema 4. Existing game packs remain readable.
- Editor and runtime playback use the saved project settings. Customize states, thresholds and stingers by editing JSON.
- Version is 0.4.0. The composer remains version 2.

## Known issues

- The new data fields are not edited through dedicated editor controls.
- A SoundFont is still external and referenced by its file path.
- Existing issues listed in earlier releases are not addressed by this format change.

## Manual verification

- Open a 0.3.6 project and compare it by ear.
- Change style, mood and states, then save and reopen.
- Play each stinger; export WAV and a game pack.
- Run the sample game and verify state changes and cues.

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.4.0

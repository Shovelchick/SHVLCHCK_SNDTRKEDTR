❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.1.0

# SHVLCHCK Soundtrack Editor 0.9.1.0: release notes

## About this release

The project file format caught up with 0.9.0.0. The published JSON schema now describes what the editor saves, a project holds all three versions of every stinger, and the format is schema 5.

## Source code

### Changed

- The project schema is now version 5. `ProjectFile.SchemaVersion` is 5, and schema 5 files are checked strictly, as schema 4 files were.
- Each cue in `stingerDefinitions` has an `alternates` list holding its second and third version, so a later change to the built-in tunes cannot change an old song. `StingerDefinition` gains `Alternates`. `Stingers.Defaults` holds the built-in versions in it, `Stingers.Definition` and `Stingers.VersionsOf` read them from the project's cue, and `Stingers.Alternates` is gone. A cue whose `alternates` is empty has one version, which every version number plays. Changing a cue's first version no longer removes the other two; edit or empty `alternates` to do that.
- Validation requires `alternates` on every cue in a schema 5 file, either empty or with exactly two versions, and checks each version like the first.
- The version is 0.9.1.0 (the packages are 0.9.1).

### Fixed

- The published schema (`docs/schema/project.schema.json`) rejected every project the editor saved. It allowed five tracks in a section instead of seven, and a number for `remix` up to 15 instead of 511. Both are corrected, and a test now compares the schema's limits with the code.

### Migration

- Projects saved as schema 1 to 4 still open. A schema 4 project saved by 0.9.0.0 or earlier opens without error: a cue that still has the original tune gets the built-in second and third version, a cue that was edited keeps only its own version, as it played before, and a project saved with thirteen cues gets the two new ones. The next save writes schema 5. A project saved as schema 5 does not open in 0.9.0.0, which refuses newer files.
- The built-in versions are copied into the project when it is opened from schema 4, so the song at that moment is the one that is kept. Re-tuning a built-in stinger in a later release will not change it.

## Known issues

- A project that is saved as schema 5 and then has its first version of a cue hand-edited still has the saved second and third versions, which may not suit the new tune.
- The editor has no controls for the saved versions of a stinger; they can be edited in the project JSON.
- Existing issues listed in earlier releases are not addressed by this release.

## Manual verification

- Open a project saved by 0.9.0.0, check it opens and plays every stinger version, save it and check the file says `"schemaVersion": 5` and every cue under `stingerDefinitions` has two `alternates`.
- Check a saved project against `docs/schema/project.schema.json` with a JSON schema validator.

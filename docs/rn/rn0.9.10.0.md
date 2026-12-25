❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.10.0

# SHVLCHCK Soundtrack Editor 0.9.10.0: release notes

## About this release

Follow-ups to the game pack panel of 0.9.9.0, progress for exports, and a way to start a new project.

## Editor

### Added

- **NEW** on the PROJECT tab, left of the file name. It starts a new project from the defaults in the config file and clears the file name and seed boxes. If there is unsaved work it asks first: "Save and start new" saves the project (the usual save dialog) and starts the new one only once that has worked, and if the save is cancelled or fails this project stays open; "Start new" discards the changes; "Keep working" goes back. Saved project files are not touched.
- **Progress bar and status** for exports. Exporting audio (WAV or OGG), a game pack, all saved projects, or MIDI now runs in the background, and a bar under the button fills as it goes, with text such as "Rendering the combat mix (3 of 14)". For a batch it also names the project. The export buttons are off until it finishes.
- **C# file** tick box in the game pack panel, for `SoundtrackSetup.cs`. "Include all components" ticks it.

### Changed

- The tick boxes in the game pack panel are smaller, with more room between them.

## Source code

### Added

- `GamePack.Export`, `GamePack.ExportArchive` and `WavExporter.Export` take an optional `progress` callback (a fraction from 0 to 1, and a description).
- `PackContents.SetupFile`, `PackManifest.Setup` (the file name, or `not-included-in-game-pack`; older packs have none) and `PackKit.IsPlayable`.
- `EditorModel.NewProject`, `EditorModel.Progress`, `JobKind` and `JobProgress`.

### Changed

- A pack exported without the C# file has no `SoundtrackSetup.cs`, lists it under "Left out of this pack" in its README, and the README shows how to use `StemPlayer` directly. A pack with no stems has no C# file, as before, and `setup` says `not-included-in-game-pack`.
- `EditorModel.Export` and `ExportMidi` run as background jobs like the pack export, so a caller waits for `Job`.
- The version is 0.9.10.0. Nothing in the program compares version strings, so the two-digit minor number needs no other change.

### Tests

- A new project is clean and has the default song and no name; saved projects are untouched by it.
- Audio and MIDI exports report their kind of progress and then clear it; a pack reports a rising fraction from 0 to 1 with a status.
- A pack without the C# file records it, has no such file and a README that explains `StemPlayer`; a pack with it names it in the manifest.

### Not tested

- How the panel, progress bars and NEW button look: drawn by the editor's own interface, which has no automated screen test. Check the panel at the 1080 minimum width, on Windows and macOS.

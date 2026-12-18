❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.2.3

# SHVLCHCK Soundtrack Editor 0.2.3: release notes

## About this release

A new window layout, a black-and-white look, a PROJECT tab for the project's details, and a new set of folders and file types. Projects and game packs are now easy to open, read and ship.

## Source code

### Added

- A PROJECT tab with FILE (name box, SAVE, LOAD), NAME, VERSION, AUTHOR, WEBSITE, DESCRIPTION, NOTES, NOTICES and the OWNERSHIP text. The seven fields are stored in the project (`Name`, `Version`, `Author`, `Website`, `Description`, `Notes`, `Notices`); older projects open with them empty.
- A SOUND tab, which holds the Template, Genre and Style selectors that used to sit above the tabs.
- An application icon, from `.github/icon`: the executable's icon and the window icon.
- The program makes `config`, `projects`, `soundtracks`, `sndtrk` and `midi` folders beside it on first start. Options has a Folders section to change projects, exported audio, game packs and MIDI folders, each with Browse and Default buttons.
- The window title shows the version, for example `SHVLCHCK_SNDTRKEDTR v0.2.3`.
- `GamePack.ExportArchive`, and `PackManifest.ReadFile`, which reads a file from a pack folder or a `.sndtrk` file.
- Copy and paste work in every text box on Windows, macOS and Linux, through the SDL library that MonoGame already ships.

### Changed

- The tab line is PROJECT, SOUND, SONG, SOUND/MIXER, MOOD/REMIX, NOTES and FILES. Notifications (the old Notices panel), Options and Help are icon buttons in the upper right, level with the title, with no border.
- The editor is never wider than 1080 points. A wider window shows black bars either side, and the window cannot be made narrower than 1080.
- Black and white is the only color scheme. The accent color, the Black and white button and High contrast are removed; old settings files still load.
- The title reads SHVLCHCK_SNDTRKEDTR with SHVLCHCK in bold. Corners are rounded the same (4) on every control, panel, tab and outline.
- The undo and redo buttons are removed. Ctrl+Z, Ctrl+Y and Ctrl+S (Cmd on a Mac) still work.
- Settings and the recovery file are in `config`, and projects are saved in `projects` by default. The 0.2.2 `Data` and `Projects` folders are renamed on first start.
- Exported WAV files go to `soundtracks`, game packs to `sndtrk` and MIDI files to `midi`. A `SHVLCHCKSNDTRK` folder from a pre-release build is renamed to `sndtrk`.
- Projects are saved as indented JSON in `.SHVLCHCK_SNDTRK_project` files instead of a `.shvlproj` zip. Old `.shvlproj` files, zipped or not, still open and appear in the Load list.
- A game pack is built in a folder named after the project, compressed into `<project name>.sndtrk` and saved in `sndtrk`. `PackManifest.Load` and `StemPlayer.Load` accept a pack folder or a `.sndtrk` file.
- The Roboto fonts and their license are inside the program, so there is no `Assets` folder to ship.
- A long NOTES, DESCRIPTION or NOTICES box shows its text wrapped. Clicking it turns it into the editable box, where long lines scroll sideways.
- Version is 0.2.3.
- The manual (`docs/man`) is updated for all of the above.

### Fixed

- A single-file Windows publish could not find its native libraries; they are loaded through the host first.

## Known issues

- Text boxes do not wrap while you type; only the unfocused view wraps.
- The `config` folder cannot be moved, because it holds the settings that say where everything else is.
- Where the macOS app will be installed is undecided. Inside a protected folder such as `/Applications`, the folders beside the program may not be writable.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.2.3

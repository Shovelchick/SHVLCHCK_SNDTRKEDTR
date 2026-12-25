❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.12.0

# SHVLCHCK Soundtrack Editor 0.9.12.0: release notes

## About this release

Documents and licenses. There are no changes to the editor's sound or behavior.

## Documents

### Added

- `docs/FAQ.md`, `docs/KNOWN-ISSUES.md`, `docs/NOTICES.md`, `docs/ROADMAP.md` and `docs/TROUBLESHOOTING.md` were empty placeholders and are now written. The roadmap lists what is done and what is open, with no dates and no plan for 1.0.
- `docs/NOTICES.md` lists each library that ships (MonoGame 3.8.6.1, NVorbis 0.10.4, SDL 2.32.10.2, OpenAL Soft 1.24.3.4, OggVorbisEncoder 1.2.2, Roboto 2.138) with its license, checked against the package metadata, the license files and the font file, and says what each license asks for. OpenAL Soft is LGPL 2 or later, confirmed from its repository.

### Changed

- `THIRD-PARTY-NOTICES.md` lists the same libraries, with versions and links to the license texts. It now includes NVorbis and SDL, which were missing.

## Manual

### Added

- 20 screenshots in `docs/man/images`, captured from the running 0.9.12.0 editor on Windows 11 with a sample project: PROJECT, SONG (with the Template list), MIXER, EQUALIZER, MOOD, EDIT (several parts and bar locks, and the remix version), STATES (with the simulator and the scrolled layer meters), FILES, the game pack panel (everything ticked and a smaller choice), the export progress bar, the NEW, recovery and Create project folder prompts, Options and Help.
- `docs/man/concepts.md`, a "Key ideas" page that explains each idea the editor uses: seed, genre, style, template, sections, parts, pad, counter-melody, mood, remix, locks, mixer, equalizer, SoundFont, game states, intensity, stingers, loops, stems, game packs, the manifest and the three ways to play music in a game.

### Changed

- The manual's folder table now says what the editor does: audio, game packs and MIDI go in the project's own folder, or in `Project` before a project is saved, unless Options sets a folder. Chapter 4 describes the Create project folder prompt and the Options panel, and warns that batch export skips projects saved in their own folder.
- Chapter 2 says that choosing a template clears the project's NAME, AUTHOR and other details, and that **Draw** is on FILES.
- The screenshot guide describes how the pictures were made instead of a failed capture.
- Out-of-date lines are corrected: five mixer channels (seven), the three built-in states (eight), WAV-only stem playback, and the package version.
- The text `not-included-in-game-pack` was damaged by an earlier edit in the manual, this changelog and the README, and is restored.

### Found while taking the screenshots

- Choosing a template clears the project's NAME, VERSION, AUTHOR, WEBSITE, DESCRIPTION, NOTES and NOTICES. The manual says so; it may not be intended.
- **Export all saved projects** looks only at the top of the projects folder, but SAVE offers to put each project in a folder of its own, so those projects are skipped.
- On STATES at the default window height, the lowest layer meters (Pad and Counter-melody) are under the bottom strip until the tab is scrolled.

## Licenses

### Added

- A `licenses` folder holds the full text of each license, copied from the NuGet packages or the projects' own repositories: MonoGame (Ms-PL), NVorbis, OggVorbisEncoder, SDL, OpenAL Soft (the LGPL text and the BSD notice for parts of it) and Roboto.
- The editor project copies `licenses` and `THIRD-PARTY-NOTICES.md` into a `licenses` folder beside the program on build and publish.

## Publishing

### Changed

- The README's publish command makes a folder, not a single file, with a macOS variant. OpenAL Soft is LGPL and must stay a separate file that users can replace; a single-file publish packs it inside the program. A test publish for Windows started the editor from the folder and wrote `openal.dll` as its own file.
- The version is 0.9.12.0.

### Not tested

- The macOS publish, and the editor on a Mac.
- Whether the MonoGame package's OpenAL Soft uses the optional parts (an HRTF data set and pffft) whose license texts are in OpenAL Soft's repository but not in the package. Their texts are not included. Have this checked before a commercial release.

## Known issues

- Existing issues listed in earlier releases are not addressed by this release. See [KNOWN-ISSUES.md](../KNOWN-ISSUES.md).

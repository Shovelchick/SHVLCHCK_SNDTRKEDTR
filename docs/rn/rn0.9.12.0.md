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

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.2.2

# SHVLCHCK Soundtrack Editor 0.2.2: release notes

## About this release

Makes the editor portable. It no longer writes to the user profile, so it can run from any folder on Windows or macOS.

## Source code

### Added

- On first start, files from the old `LocalAppData/SHVLCHCK/SoundtrackEngine` folder are copied to the new `Data` folder, and an old `Documents/SHVLCHCK Soundtrack Engine` projects folder is moved to `Projects`.

### Changed

- Settings and the recovery file are kept in a `Data` folder beside the program instead of `LocalAppData`.
- The default project folder is now `Projects`, beside the program. A folder chosen in Options is not touched.
- The first line of every `.cs` file now reads `// SHVLCHCK_SNDTRKEDTR`; the copyright and Apache 2.0 lines are unchanged.
- The manual (`docs/man`) uses the new name, version 0.2.2, and describes the `Data` and `Projects` folders and the one-time upgrade copy.
- Version is 0.2.2.

### Fixed

None.

## Known issues

- Where the macOS app will be installed is undecided. Inside a protected folder such as `/Applications`, the `Data` and `Projects` folders may not be writable.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.2.2

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.13.0

# SHVLCHCK Soundtrack Editor 0.9.13.0: release notes

## About this release

Three fixes for problems found while taking the manual's screenshots in 0.9.12.0.

## Editor

### Fixed

- Choosing a template keeps the project's NAME, VERSION, AUTHOR, WEBSITE, DESCRIPTION, NOTES and NOTICES. Only the music changes (genre, style, seed, tempo, mix, mood, remix and locks). NEW still clears the details.
- **Export all saved projects** finds projects saved in the projects folder and in the folders inside it, so projects saved in a folder of their own are no longer skipped. A project that appears more than once (in two places, or with both file extensions) is exported once, and recovery (autosave) files are skipped. Folders deeper than one level are not searched.
- On STATES, the seven layer meters now sit in two columns under the Game simulator, so all of them are visible at the default window size and at the minimum width of 1080, without scrolling. The meters are no longer below the bottom strip.

## Tests

### Added

- A template keeps the project details and NEW clears them.
- The batch finds projects in their own folders, lists each project once and skips recovery files.
- The batch exports a project saved in its own folder.

## Manual

### Changed

- Chapters 1 to 4 and the reference describe the three fixes; the "known limitations" and troubleshooting rows for the two project problems are removed.
- The STATES screenshots show the layer meters in their new place, and the scrolled-meters screenshot is removed.

## Known issues

See [KNOWN-ISSUES.md](../KNOWN-ISSUES.md).

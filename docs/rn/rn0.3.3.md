❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.3

# SHVLCHCK Soundtrack Editor 0.3.3: release notes

## About this release

A steadier PROJECT tab, and the editor's defaults moved out of the code into a file you can edit.

## Source code

### Added

- `config/editor.json`, written with the built-in values the first time the editor runs. It holds the names of the `projects`, `soundtracks`, `sndtrk` and `midi` folders, the window size and the widest the editor is drawn (`window.contentWidth`, 1080), the text size, the audio latencies and autosave interval, the song the editor opens with (seed, genre and style), and the color of each part. A missing or senseless value is replaced by the built-in one, and a file that cannot be read is left alone while the built-in values are used. The editor class is `EditorConfig`; the manual's reference chapter lists every setting.

### Changed

- The PROJECT tab always has room for its marker, so it no longer widens, and moves the other tabs, when there is unsaved work. The marker is a white dot instead of `*`.
- The folder names, window size, minimum window width, text size, latencies, autosave interval, starting song and part colors are read from `editor.json` instead of being fixed in the code. The folder for `config` itself, `settings.json` (what Options changes) and the file formats stay fixed.
- Version is 0.3.3.

## Known issues

- Text boxes do not wrap while you type; only the unfocused view wraps.
- The `config` folder cannot be moved or renamed, because it holds the settings that say where everything else is.
- Where the macOS app will be installed is undecided.
- `editor.json` is read when the editor starts, so a change needs a restart.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.3

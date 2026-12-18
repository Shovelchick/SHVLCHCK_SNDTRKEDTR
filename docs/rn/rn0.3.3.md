❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.3

# SHVLCHCK Soundtrack Editor 0.3.3: release notes

## About this release

A steadier PROJECT tab, and the editor's defaults moved out of the code into a file you can edit.

## Source code

### Added

- `config/editor.json`, written with the built-in values the first time the editor runs. It holds the names of the `projects`, `soundtracks`, `sndtrk` and `midi` folders, the window size and the widest the editor is drawn (`window.contentWidth`, 1080), the text size, the audio latencies and autosave interval, the song the editor opens with (seed, genre and style), and the color of each part. A missing or senseless value is replaced by the built-in one, and a file that cannot be read is left alone while the built-in values are used. The editor class is `EditorConfig`; the manual's reference chapter lists every setting.
- An exported `.sndtrk` game pack now holds what a game needs to play it besides the runtime libraries: a `README.md` with setup steps, including how to get the libraries (build the repository, or use NuGet if published), and `SoundtrackSetup.cs`, a class written for that pack that loads it, plays and updates it, changes state (a method for each state the pack has, such as `Combat()`), and plays its stingers by name. A pack in OGG gets only the README, which says to export WAV. The code is `PackKit`.

### Changed

- The recovery copy of unsaved work is kept in an `autosave` folder beside the program. A copy left in `config` by an earlier version is moved there on the first start. The folder's name is `folders.autosave` in `editor.json`, and Options has a "Keep unsaved work in" row with Browse and Default, like the other folders.
- On EQUALIZER every shown curve can be dragged up or down at any point, not just by its dots: the pitch you pick up follows the pointer, and the bands near it share the change. The curve under the pointer is drawn thicker, and dragging one makes its row the selected one. Double-click a dot to put its band back to zero.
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

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.4

# SHVLCHCK Soundtrack Editor 0.3.4: release notes

## About this release

Game packs that come with their own setup instructions and C# file, a whole-song waveform, an equalizer you can drag from any point, and a separate folder for unsaved work.

## Source code

### Added

- An exported `.sndtrk` game pack now holds what a game needs to play it besides the runtime libraries: a `README.md` with setup steps, including how to get the libraries (build the repository, or use NuGet if published), and `SoundtrackSetup.cs`, a class written for that pack that loads it, plays and updates it, changes state (a method for each state the pack has, such as `Combat()`), and plays its stingers by name. A pack in OGG gets only the README, which says to export WAV. The code is `PackKit`.
- A whole-song waveform under the live waveform on SONG. It is rendered in the background when the song plays and again, while it plays, after a change to the song, tempo, octave, sound or game state; the old drawing stays until the new one is ready. A white box marks where the live waveform is, at least 8 pixels wide so it can be seen. It is the same drawing as on FILES, and Draw there fills it too.

### Changed

- The live waveform on SONG is 110 high again, as it was before 0.3.2 doubled it.
- The recovery copy of unsaved work is kept in an `autosave` folder beside the program. A copy left in `config` by an earlier version is moved there on the first start. The folder's name is `folders.autosave` in `editor.json`, and Options has a "Keep unsaved work in" row with Browse and Default, like the other folders.
- On EQUALIZER the dots are the setting, and the curve passes through them. The value of a band is now how much the sound is raised or lowered at that band's pitch, not the gain of one filter. The five filters are all wide bells (Q 0.7), and their gains are worked out so the curve goes through each dot, so a band's filter can be turned up to 24 dB to give a 12 dB dot; the controls still go from -12 to +12. Drag a curve up or down and the dot nearest where you picked it up follows the pointer while the others stay where they are. The curve under the pointer is drawn thicker, and dragging one makes its row the selected one. Double-click a dot to put it back to zero. The dB labels sit on their lines. Equal settings give an almost level curve (within about 2 dB between dots), and the curve fades to flat beyond the outer dots.
- Version is 0.3.4.

## Known issues

- Text boxes do not wrap while you type; only the unfocused view wraps.
- The `config` folder cannot be moved or renamed, because it holds the settings that say where everything else is.
- Where the macOS app will be installed is undecided.
- `editor.json` is read when the editor starts, so a change needs a restart.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.4

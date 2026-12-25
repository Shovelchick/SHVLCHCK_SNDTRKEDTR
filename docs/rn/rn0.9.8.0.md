❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.8.0

# SHVLCHCK Soundtrack Editor 0.9.8.0: release notes

## About this release

The "small things" from the code review of 0.9.5.0. Nothing is added and no file format changes.

## Source code

### Fixed

- **Settings file saved safely.** `EditorSettings.Save` wrote the file in place, so a crash during the write left a broken file and the next start quietly used the defaults. It now writes a `.tmp` file and moves it over the old one, as `ProjectFile.Save` does.
- **A NaN cannot reach the speakers.** `SoundtrackOutput` turned every sample into 16 bits without checking for NaN, so a NaN from any effect became a loud click. It now becomes silence. (This guards the output only. It does not stop a NaN from spreading inside a filter, and no such NaN has been found.)
- **The caret moves over whole characters.** In text boxes the arrow keys, Backspace and Delete moved by one UTF-16 unit, so they could split an emoji or a letter with a separate accent. They now move by one visible character.

### Changed

- `MacClipboard` is now `SystemClipboard`, since it serves every system. The class comment no longer tells the story of the old name.
- The comment on `FileDialogs` no longer says "ImGui has none".
- `docs/ARCHITECTURE.md` describes the audio engine, the export formats and the NAudio section in the way things are now (own `SynthInstrument`, `SoundFontSynth`, `WavFile`, `MidiFile`, `OggVorbisDecoder`), and says the NAudio section records a plan that was dropped.

### Tests

- Saving settings twice leaves one file, with the second values and no `.tmp` file.
- The caret steps over an emoji, over a letter with an accent, and stops at both ends of the text.

### Not tested

- The NaN guard has no test, because the output buffer is only filled by the audio thread with a real device.

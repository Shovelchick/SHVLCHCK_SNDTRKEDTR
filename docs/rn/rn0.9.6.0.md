❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.6.0

# SHVLCHCK Soundtrack Editor 0.9.6.0: release notes

## About this release

Five fixes from a code review of 0.9.5.0. Nothing is added and no file format changes.

## Source code

### Fixed

- **Clicks when the filter cutoff changed.** `LowPassFilter.Set` cleared the filter's memory, so every cutoff change cut the sound and restarted it from silence. The cutoff glide in `SongRenderer` did this on every 64 frames, and `StemPlayer` did it at every state change. `Set` now keeps the memory. The new `LowPassFilter.Reset` clears it, and a new SoundFont note uses it. In a test, the largest jump between samples during a sweep was 17 times smaller.
- **Damaged Ogg Vorbis files.** A damaged file could make `OggVorbisDecoder` throw `OverflowException` or `IndexOutOfRangeException`, which games do not expect. It now checks the size of the comment texts and of codebooks, and any such failure while reading is reported as `InvalidDataException`.
- **AltGr in text boxes on Windows.** AltGr counts as Control plus the right Alt there, and the editor took that for a shortcut and ignored the typed character. Characters such as @ and { now type on layouts that use AltGr.
- **`editor.json` with `"partColors": null`.** It crashed the editor at start. The built-in colours are used instead.
- **Damaged projects from before schema 5.** A missing field in an older project could crash the editor. It is now reported as a damaged project, like other damaged files.

### Tests

- A filter that is retuned while sound passes does not jump; `Reset` clears the memory.
- 1,500 randomly damaged Ogg files, and two with huge sizes, give `InvalidDataException` or decode, and nothing else.
- Which keys count as the shortcut key, including AltGr; a null colour list in `editor.json`; an older project with a missing field.

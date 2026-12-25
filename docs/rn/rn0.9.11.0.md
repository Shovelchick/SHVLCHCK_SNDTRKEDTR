❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.9.11.0

# SHVLCHCK Soundtrack Editor 0.9.11.0: release notes

## About this release

Four small fixes from a review of 0.9.10.0, all about exports and the NEW button.

## Editor

### Fixed

- **Closing the editor during an export** no longer leaves a half-written audio file. The editor waits (up to a minute) for the export to finish before it closes, and audio files are now written under a temporary name and renamed once they are whole.
- **The progress bar** of a running export now shows on every tab, under the top bar. On the FILES tab it stays under the button that started the export.
- **Save and start new** keeps what the save said. The message now reads, for example, "Saved my-theme. Started a new project." and a note that the save had to use the default folder is no longer lost.

## Source code

### Changed

- `AudioFile.Write` writes to `<path>.tmp` and moves it into place, and removes the temporary file if the write fails.
- `EditorModel.WaitForJob` waits for the running export; the editor calls it as it closes.
- `EditorGame.JobBar` takes an optional kind, and shows any running export when given none.
- A statement in `PackKit` that had ended up on the same line as a brace is on its own line again. Nothing changes in the output.
- The version is 0.9.11.0.

### Not tested

- The progress bar on the other tabs and the closing wait: drawn and run by the editor itself, which has no automated screen test. Start an export, switch tabs, then close the editor, on Windows and macOS.

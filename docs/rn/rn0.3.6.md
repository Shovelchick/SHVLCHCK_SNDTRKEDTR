❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.6

# SHVLCHCK Soundtrack Editor 0.3.6: release notes

## About this release

A fix for starting the editor on macOS, and more unit tests.

## Source code

### Fixed

- A single-file publish for macOS (`osx-arm64`) crashed at startup with "Failed to load library: libSDL2-2.0.0.dylib". The publish unpacks its native libraries to a folder MonoGame does not search. The editor now loads `libSDL2-2.0.0.dylib`, `libopenal.dylib` and `cimgui.dylib` itself at startup on macOS, as it already did for the DLLs on Windows. `dotnet run` and the Windows publish are unchanged.

### Added

- More unit tests: the composer and arranger, random numbers and music helpers, the editor model and its settings, pack kits and file export, the player's states and packs, and the MonoGame output.

### Changed

- Version is 0.3.6.

## Known issues

- Text boxes do not wrap while you type; only the unfocused view wraps.
- The `config` folder cannot be moved or renamed, because it holds the settings that say where everything else is.
- Where the macOS app will be installed is undecided.
- `editor.json` is read when the editor starts, so a change needs a restart.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.6

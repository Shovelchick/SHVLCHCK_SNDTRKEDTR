❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.1.0

# SHVLCHCK Soundtrack Editor 0.1.0: release notes

## About this release

First release, built in six phases on 16 December 2026 (named SHVLCHCK Soundtrack Engine at the time).

## Source code

### Added

- Seeded adventure theme, adaptive game states and loop export (phase 1).
- Sections, crossfades, stingers, ducking, beat events, project files, undo and redo (phase 2).
- Genres (adventure, classical, rock, pop), styles (chiptune, electronic, realistic through SoundFont), presets, mixer and effects (phase 3).
- Mood sliders, remixes, variations with locks, piano roll and waveform view (phase 4).
- WAV and OGG export, stem export, game packs, MIDI import and export, stem playback (phase 5).
- Text size and high contrast settings, templates, runtime NuGet packages and cross-platform CI (phase 6).
- Architecture plan and phase 0 risk spikes.

### Changed

None.

### Fixed

- JSON metadata is generated at build time so AOT-published games can load music.

## Known issues

- No SoundFont is included.
- Peaks are soft-clipped rather than limited.
- Echo and drive do not apply to SoundFont parts.
- Single-sample import is not built yet.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.1.0

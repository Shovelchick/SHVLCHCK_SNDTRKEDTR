❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.2

# SHVLCHCK Soundtrack Editor 0.3.2: release notes

## About this release

The equalizer curve can be dragged, parts have colors, and the seed on the bottom strip says more.

## Source code

### Added

- On EQUALIZER, drag a dot on the response curve up or down to change its band, to the nearest tenth of a decibel. Double-click a dot to put its band back to zero. Parts that cannot be changed with a SoundFont cannot be dragged either.
- Part colors, used wherever a part is named or drawn: the mixer, the equalizer rows and curve, the layer meters on STATES, the part choices and notes on EDIT, and the parts you keep on MOOD. Drums are red, bass yellow, harmony blue, melody green and percussion orange. The master stays white. This is the one exception to the black-and-white look.

### Changed

- The seed on the bottom strip also shows the genre and style, the key and the playing tempo, for example `Seed 1  |  Adventure, Chiptune  |  C Major  |  120 BPM`. Whatever does not fit beside the buttons is left out, last the genre and style. Hover over it for the whole sentence.
- Version is 0.3.2.

## Known issues

- Text boxes do not wrap while you type; only the unfocused view wraps.
- The `config` folder cannot be moved, because it holds the settings that say where everything else is.
- Where the macOS app will be installed is undecided.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.2

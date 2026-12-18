❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.5

# SHVLCHCK Soundtrack Editor 0.3.5: release notes

## About this release

The equalizer reworked so that the dots are the curve.

## Source code

### Changed

- On EQUALIZER the dots are the setting, and the curve passes through them. The value of a band is now how much the sound is raised or lowered at that band's pitch, not the gain of one filter. The five filters are all wide bells (Q 0.7), and their gains are worked out so the curve goes through each dot, so a band's filter can be turned up to 24 dB to give a 12 dB dot; the controls still go from -12 to +12. Drag a curve up or down and the dot nearest where you picked it up follows the pointer while the others stay where they are. The curve under the pointer is drawn thicker, and dragging one makes its row the selected one. Double-click a dot to put it back to zero. The dB labels sit on their lines. Equal settings give an almost level curve (within about 2 dB between dots), and the curve fades to flat beyond the outer dots.
- The equalizer's five filters are all wide bells (the outer two were shelves), so neighbouring bands blend into one smooth shape instead of humps with dips between them.
- The scale of the response graph is -15 to +15 dB, and each dB label sits on its line.
- Version is 0.3.5.

## Known issues

- Text boxes do not wrap while you type; only the unfocused view wraps.
- The `config` folder cannot be moved or renamed, because it holds the settings that say where everything else is.
- Where the macOS app will be installed is undecided.
- `editor.json` is read when the editor starts, so a change needs a restart.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.5

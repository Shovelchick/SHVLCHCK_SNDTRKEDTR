❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.0

# SHVLCHCK Soundtrack Editor 0.3.0: release notes

## About this release

The tabs to the right of PROJECT are reorganized so each one has one job, and the play controls are always in reach.

## Source code

### Added

- An **EQUALIZER** tab and engine: five bands (80 Hz and 10 kHz shelves; 300 Hz, 1 kHz and 3.5 kHz bells), -12 to +12 dB, for each of the five parts and for the whole mix, with a curve of the result. In Core, `Tone` is the setting, `Channel.Eq` is a part's equalizer and `Mix.Master` is the master's; older projects open flat. In Audio, `Equalizer.Frequencies`, `Equalizer.Names` and `Equalizer.ResponseDb` describe it, and the renderer applies it, so live playback, WAV and OGG export and game packs all have it. A SoundFont plays every part through one sampler, so only the master works with one.
- A live waveform on SONG, fed by the new `SoundtrackPlayer.CopyRecent`, which copies the latest rendered sound for display.
- A **STATES** tab: Game state and Intensity and the stingers on the left; the game simulator and layer meters on the right.
- Play, stop and end buttons at the left of the bottom strip on every tab.
- On FILES, the folder each export goes to, with an **Open folder** button (Windows, macOS and Linux), and the SoundFont loader.
- Help starts with a short description of the tab you are on.

### Changed

- The tab line is PROJECT, SONG, MIXER, EQUALIZER, MOOD, STATES, EDIT and FILES. SOUND/MIXER is now MIXER, MOOD/REMIX is MOOD, ADAPT is STATES and NOTES is EDIT.
- **Template, Genre and Style** moved from SOUND/MIXER to SONG; the SOUND tab is gone. MIXER has a note about SoundFonts, which are loaded on FILES.
- **SONG** has the starting point, the seed, tempo, octave, sections and the live waveform. Its transport moved to the bottom strip and its stingers to STATES.
- **FILES** has two columns: the song's waveform on top, then Audio and Game pack on the left, MIDI and SoundFont on the right. Export WAV moved here from SONG.
- **NOTES** is renamed **EDIT**.
- On PROJECT the bottom strip no longer shows the seed line. The space shows the saved, opened and loaded messages.
- Section headings on every tab are centered capitals, like the PROJECT tab's. The mixer table has fixed column widths, which stops the Pan column shrinking.
- Version is 0.3.0. The manual is updated for the new tabs and the equalizer.

## Known issues

- Text boxes do not wrap while you type; only the unfocused view wraps.
- The `config` folder cannot be moved, because it holds the settings that say where everything else is.
- Where the macOS app will be installed is undecided.

<br/>

***

❰ [Back to repository main page](../../README.md) ❬ [Changelog](../CHANGELOG.md) ❬ Release 0.3.0

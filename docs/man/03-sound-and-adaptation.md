# 3. Sound and adaptive music

[Manual contents](README.md) · [Key ideas](concepts.md) · [Previous](02-composing.md) · [Next: Projects and exports](04-projects-and-exports.md)

## Mix a soundtrack

Open **MIXER**. The seven part channels are independent; the mix is stored in
the project. Use headphones or speakers at a moderate level and compare changes at equal
perceived loudness.

![MIXER tab: Tempo and Octave sliders; a row for each of the seven parts with Volume, Pan, Reverb and Echo sliders and Mute and Solo boxes; the shared reverb room size, echo time and echo repeats](images/mixer-tab.png)

Each part's row is drawn in the part's color. **Tempo** and **Octave** are at the top, the part rows are in the
middle, and the settings shared by every part are under **Shared effects**. Below them, a note under
**SoundFonts** says what the Realistic style needs; scroll down to read it.

| Control | Range | Use |
| --- | --- | --- |
| Volume | 0–1.5 | Adjust the role level; 1 is unity for this control |
| Pan | -1 to +1 | Left to right; 0 is center |
| Reverb | 0–1 | Amount of room sound for the role |
| Echo | 0–1 | Amount of delayed signal (not used with active SoundFont) |
| Mute | On/off | Silence a role |
| Solo | On/off | Hear only selected solo roles, subject to other playback controls |
| Reverb room size | 0–1 | Shared room size |
| Echo time | 0.25–2 beats | Shared delay interval in musical beats |
| Echo repeats | 0–0.8 | Shared feedback amount |

Try reducing Harmony and Percussion before increasing Melody or Bass. Test Combat
with all layers enabled to hear the densest mix. Solo and mute are useful diagnostics;
clear temporary settings before exporting. Selecting another style resets the mixer.
The renderer uses soft clipping; it does not include look-ahead limiting or loudness
normalization. Use an external audio tool for final loudness measurement if needed.

## Shape the sound with the equalizer

Parts have the same color wherever they appear in the editor: drums red, bass yellow, harmony blue, melody green, percussion orange, pad purple and counter-melody pink. The master is white.

![EQUALIZER tab: the response graph with the Master curve raised at 80 Hz and lowered at 10 kHz, and a row of five bands for Master and each part](images/equalizer-tab.png)

Open **EQUALIZER**. Each row is one part, and the first row, **Master**, is the whole mix. A row has five bands, at 80 Hz, 300 Hz, 1 kHz, 3.5 kHz and 10 kHz. Each band goes from -12 to +12 decibels, and is how much the sound is raised or lowered at that pitch: the curve passes through the dots. Drag a curve up or down and the dot nearest where you picked it up follows the pointer, while the others stay (double-click a dot to zero it). Tick **SHOW** beside a row to draw its curve in the response; several can be shown together, each in its part's color. Click a part's name to
see its response drawn as a curve at the top; **Flat** puts a row back to zero.

| Row | Applied | Use |
| --- | --- | --- |
| A part (Drums, Bass, Harmony, Melody, Percussion, Pad, Counter-melody) | Before the part's pan, reverb and echo | Make the bass warmer, thin out the harmony, soften the melody |
| Master | After the reverb and echo, before the final soft clipping | Brighten or darken the whole mix |

The equalizer is stored in the project, so it is used by the editor, by WAV and OGG exports, and by game packs
(each stem and state mix is rendered with it). With a SoundFont, every part comes out of one sampler, so
the part rows are disabled and only Master works. Boosting a band makes the sound louder, so lower the part's
volume to make room. Flat rows cost no processing.

## Load realistic instruments

1. Obtain a legitimately licensed SoundFont file with the extension `.sf2`.
2. Choose **Realistic** in the Style selector.
3. Open **FILES**, locate **SOUNDFONT** (right column, under MIDI).
4. Click **Browse...** and choose the file, or enter its absolute path.
5. Click **Load** on that row. The status strip reports the result.
6. Confirm that the row displays the selected path and listen to the song.

The SoundFont supplies sampled instrument sounds; the genre determines musical parts and
programs, which are copied into each project and used on later loads. Changing style replaces saved patches; changing genre updates the programs. The engine ships no SoundFont, and a sampled style plays synthesized fallback
voices if no bank is available. Echo and synth drive are not applied to SoundFont parts;
the editor disables echo controls when the sampled style has a selected path.

The project references the SoundFont by path; the file is not embedded. Keep the source
file and license with your project backup, and reload it from the new location when
moving to another machine. SoundFonts are loaded into memory, so profile larger banks
before deploying on constrained hardware.

## Understand adaptive music

The runtime supports two complementary techniques:

- **Vertical adaptation:** layers fade in/out without changing the musical section.
- **Horizontal adaptation:** jump to another section or crossfade to a different theme
  at a beat, bar or phrase boundary.

The built-in states use both intensity and a low-pass filter. Higher intensity does not
automatically raise overall volume: it determines which roles are eligible to play.

### Game state reference

| State | Intensity | Filter | Default active roles (before mixer/arrangement) |
| --- | ---: | --- | --- |
| Exploration | 0.40 | Open | Harmony, Pad, Bass, Melody |
| Combat | 1.00 | Open | All but the Counter-melody (muted) |
| Safe | 0.35 | Open | Harmony, Melody (Drums, Bass, Percussion, Pad, Counter-melody muted) |
| Stealth | 0.80 | Open | Bass, Percussion (Drums, Harmony, Melody, Pad, Counter-melody muted) |
| Chase | 1.00 | Open | Drums, Bass, Harmony, Percussion (Melody, Pad, Counter-melody muted) |
| Boss | 1.00 | Open | All seven |
| Paused | 0.20 | 600 Hz low-pass | Bass, Harmony (everything else muted) |
| Low health | 0.55 | 800 Hz low-pass | Harmony, Pad, Bass, Drums (Melody and Counter-melody explicitly muted) |

The threshold to join each layer is Harmony 0.00, Pad 0.10, Bass 0.15, Melody 0.30, Drums 0.50, Counter-melody 0.55,
Percussion 0.75. A layer that is already on can remain on until intensity falls more than
0.05 below its join threshold. This hysteresis avoids rapid toggling near a boundary.
Muted roles stay silent regardless of intensity. The mixer and generated notes also
determine whether a role is audible.

These are defaults, not fixed rules for schema 5 projects. The `states` array holds names, intensity, cutoff (Hz) and muted roles; the `layers` object holds each role threshold and hysteresis. Edit the project JSON to customize them. Preserve the names `exploration`, `combat` and `low health`; extra uniquely named states are allowed. A project that saved only the original three still gets `safe`, `stealth`, `chase`, `boss` and `paused` with their defaults. F1–F3 change to the first three states; the other five have no shortcut.

### Change states in the editor

![STATES tab: the eight game-state buttons with Combat chosen, the Intensity slider, the stinger buttons, the Game simulator and the layer meters](images/states-tab.png)

The left side of **STATES** is **Game state** (the eight buttons and the **Intensity** slider) and **Stingers**. The
right side is the **Game simulator** and the **Layers**, one meter for each part. A filled meter means the part is playing.
The tab fits the minimum window width of 1080; in a window of the default height the lowest meters are below the
bottom strip, so scroll down to see all seven.

![STATES tab scrolled down, showing the Pad and Counter-melody meters at the bottom of the list](images/states-scrolled-layers.png)

1. Open **STATES** and play the theme (the Play icon is at the left of the bottom strip).
2. Click **Combat**. A pending-state message indicates the next bar transition.
3. Wait until the change has happened and compare the layer meters.
4. Drag **Intensity** from 1 toward 0. Observe the layers fade as thresholds are crossed.
5. Select another state; the state's default intensity replaces the manual value.

The state is scheduled on the next bar, not instantly. A game's commands and audio
buffering can introduce an additional small delay. Intensity overrides are transient,
not part of the saved composition. Offline exports use the last chosen state's own
settings, not the transient intensity slider.

### Game simulator exercise

The simulator is in the right side of the STATES tab.

Besides Health and Enemies nearby, it has five checkboxes: Boss fight, Being chased, Sneaking, In a safe place and Game paused. Several can be ticked at once, so the simulator tries these rules in order and the first match wins. The line under the checkboxes names the state that won and why.

| Order | Rule | State |
| ---: | --- | --- |
| 1 | Game paused is ticked | Paused |
| 2 | Health is below 0.30 | Low health |
| 3 | Boss fight is ticked | Boss |
| 4 | Being chased is ticked | Chase |
| 5 | Enemies nearby is ticked | Combat |
| 6 | Sneaking is ticked | Stealth |
| 7 | In a safe place is ticked | Safe |
| 8 | None of the above | Exploration |

![The simulator with Boss fight ticked: the line under the checkboxes reads "State: boss, because a boss fight is on.", and Boss is lit in Game state](images/states-simulator-boss.png)

Set Health to 1.0, check Enemies nearby, and wait a bar. Check Boss fight and the music grows (the Counter-melody joins). Lower Health to 0.2; low health takes precedence. Check Game paused and everything else gives way to the quiet, muffled mix. Untick them one by one to hear each state in turn. The same order is easy to copy into a game; the engine does not read a game's player health itself, so adapt this logic to your own game.

## Section transitions, crossfades and ending

Use the A/B buttons to request an alternate musical section at the next four-bar phrase
boundary. For a different genre, seed/theme or sound that changes the cue, the live
player supports crossfading; the default runtime fade is two seconds, starting on the
next bar. For edits compatible with the current harmonic framework, the editor revises
the playing notes in place. Play/F5 explicitly restarts immediately.

Use **End** for a musical outro and eventual silence; the runtime defaults to a bar
boundary. Use **Stop** when you need to stop right away (queued audio can still be heard
briefly). There is no pause/resume button in this editor.

## Stingers and dialogue

Stingers are short event cues built from the live theme's key, chord, tempo and sound.
The runtime schedules them at the next beat by default and dips the underlying music.
In the editor the stinger buttons are on the **STATES** tab, under Game state (see the picture of the tab above;
**Dialog** is the last button of the first row).

| Button | Runtime enum | Suggested use |
| --- | --- | --- |
| Victory | Victory | Winning a fight |
| Level up | LevelUp | Advancement |
| Game over | GameOver | End of a run |
| Item get | ItemGet | Valuable item obtained |
| Quest complete | QuestComplete | Objective completed |
| Danger | Danger | Threat detected |
| Boss appears | BossAppears | Boss introduction |
| Discovery | Discovery | Secret or new information |
| Checkpoint | Checkpoint | Save point reached |
| Life lost | PlayerDeath | A player life lost |
| Low time | LowTime | Timer warning |
| Puzzle solved | PuzzleSolved | Successful puzzle |
| Area entered | AreaEntered | Entry into a new region |
| Failure | Failure | A wrong answer, a locked door or a failed quest |
| Reinforcements | Reinforcements | Allies or a power-up arriving in the middle of a fight |

Every stinger has three versions, so a cue heard hundreds of times does not sound the same each time. The
first version is the original tune and the other two are built in, and a project saves all three. A game still asks for a stinger by
its name, and the player chooses a version for itself, never the same one twice in a row for that
stinger. To ask for one, pass its number: `Stinger(StingerKind.ItemGet, version: 1)` plays the second
version (counting from 0). In the editor, a click on a stinger button plays the first version and each
click after that plays the next, then the first again; the button's tooltip says which is next. The
`MusicEvent` raised when a stinger begins has the version that played in `Version`.
A cue whose `alternates` list is emptied in JSON has only its first version.

**Dialog** is not a stinger: it lowers music temporarily (two seconds in the editor).
In a game, use `Duck` with an appropriate duration and gain for your dialogue.

Trigger cues once per event, not every frame. Listen for the boundary timing; do not
expect the cue to sound at the exact frame the button is pressed. The exported stingers
are fixed one-shots in the exported theme's key, not dynamically reharmonized audio.

The definitions of all fifteen cues are saved in `stingerDefinitions`. Their duration is in bars, pitched events use sixteenth-note steps, relative degrees and velocities, and drum events use fixed MIDI pitches. `followsChord` makes the degree follow the sounding chord. Edit these settings in JSON, keeping all fifteen names. A project saved before Failure and Reinforcements existed gets their original definitions when it is opened. Each cue also holds its second and third version in `alternates` (none, or exactly two), so a later change to the built-in tunes cannot alter an old song. Refer to the [project schema](../schema/project.schema.json).

Source references: [game state and thresholds](../../src/SHVLCHCK.Soundtrack.Runtime/GameState.cs),
[runtime player](../../src/SHVLCHCK.Soundtrack.Runtime/SoundtrackPlayer.cs),
[editor controls](../../src/SHVLCHCK.Soundtrack.Editor/EditorGame.cs),
[sound selection](../../src/SHVLCHCK.Soundtrack.Audio/Sound.cs),
[stinger definitions](../../src/SHVLCHCK.Soundtrack.Core/Stingers.cs).

# Key ideas

[Manual contents](README.md) · [Next: Installation and first soundtrack](01-getting-started.md)

This page explains the ideas that the rest of the manual builds on. Read it once, then use it as a
glossary. Each idea names the chapter that covers it in full. You need no music theory.

## How a soundtrack is made

```text
seed + genre  ->  song (the notes)  ->  mood and remix  ->  style + mixer + equalizer  ->  sound
                                                                       |
                                          game state + intensity  -----+---> live music, or audio files
```

1. **Seed and genre make the notes.** The composer turns a whole number (the **seed**) and a **genre**
   into a complete song. The same seed and genre always give the same notes.
2. **Mood and remix reshape the notes.** They change how the song is played, such as faster, sadder or
   swung, and leave the stored notes alone.
3. **Style, mixer and equalizer make the sound.** The **style** chooses the instruments, and the
   mixer and equalizer set levels, pan, room sound and tone.
4. **Game state and intensity choose what is heard.** In a game, the state decides which parts play.

## The song

| Idea | What it is | More |
| --- | --- | --- |
| **Seed** | A number from 0 to 2,147,483,647 that picks the musical material. A different seed is a different song. Keep the project file: it stores the actual notes, and the seed alone cannot rebuild a song you have edited | [Chapter 2](02-composing.md#generate-and-audition-a-seed) |
| **Genre** | The rules for the writing: rhythm, chords, tune and tempo. Adventure, Classical, Rock, Pop, Ambient, Horror, Synthwave and Orchestral | [Chapter 2](02-composing.md#genre-and-style) |
| **Style** | How the song sounds: the instruments and the mixer's starting values. It does not change the notes, so any genre works with any style | [Chapter 2](02-composing.md#genre-and-style) |
| **Template** | A ready-made starting point: a genre, a style, a seed and sometimes a mood. Choosing one replaces the song | [Chapter 2](02-composing.md#select-a-template) |
| **Section** | A named part of the song: Intro, A, B, C, Break and Outro. The song plays Intro, then A, B, A and C, and repeats those four. The Break is a quiet four-bar rest that plays only when asked. The Outro ends the song | [Chapter 2](02-composing.md#tempo-octave-and-structure) |
| **Bar, beat, BPM** | The song is in 4/4: four beats to a bar. BPM is beats a minute, so 120 BPM is a bar every two seconds | [Chapter 2](02-composing.md#music-terminology) |
| **Part (layer)** | One voice of the music: Drums, Bass, Harmony, Melody, Percussion, Pad and Counter-melody. Each has its own color everywhere in the editor | [Chapter 2](02-composing.md#music-terminology) |
| **Pad** | Long chords held under everything, which fill out the sound | [Chapter 2](02-composing.md#music-terminology) |
| **Counter-melody** | A quieter second tune that answers the melody. The biggest themes bring it in last | [Chapter 2](02-composing.md#music-terminology) |
| **Key and mode** | The home note and the scale. Major sounds bright, minor sounds dark | [Chapter 2](02-composing.md#music-terminology) |

## Shaping the song

| Idea | What it is | More |
| --- | --- | --- |
| **Mood** | Three sliders, Energy, Tension and Brightness, that reshape the song when it is played | [Chapter 2](02-composing.md#shape-the-mood) |
| **Remix** | Nine checkboxes, such as Slower, Sadder, Half-time, Swing and Muffled, that change how the song is played | [Chapter 2](02-composing.md#remixes) |
| **Stored notes and arranged notes** | The stored notes are the song you composed or edited. The arranged notes are what you hear after mood and remix. The EDIT tab says when it is showing the arranged version, and **Keep it and edit** makes them the stored ones | [Chapter 2](02-composing.md#edit-the-notes) |
| **Variation and locks** | **Vary the rest** rewrites the song's notes. Locks protect what you like: a **part lock** (MOOD) protects one part in every section, and a **bar lock** (EDIT) protects every part in one bar of one section | [Chapter 2](02-composing.md#create-a-variation-without-losing-a-motif) |
| **Undo** | Ctrl+Z and Ctrl+Y go back and forward through your changes. Loading a project clears the history | [Chapter 4](04-projects-and-exports.md#undo-and-redo) |

## The sound

| Idea | What it is | More |
| --- | --- | --- |
| **Mixer** | Volume, pan, reverb, echo, mute and solo for each part, plus room and echo settings shared by all | [Chapter 3](03-sound-and-adaptation.md#mix-a-soundtrack) |
| **Equalizer** | Five tone bands for each part and for the whole mix, to make a sound warmer or thinner | [Chapter 3](03-sound-and-adaptation.md#shape-the-sound-with-the-equalizer) |
| **SoundFont** | A `.sf2` file of recorded instruments that the Realistic style plays. None is included | [Chapter 3](03-sound-and-adaptation.md#load-realistic-instruments) |

## Music that reacts to a game

| Idea | What it is | More |
| --- | --- | --- |
| **Game state** | A named situation with its own sound: Exploration, Combat, Low health, Safe, Stealth, Chase, Boss and Paused. Each says how intense the music is, how muffled, and which parts are silenced | [Chapter 3](03-sound-and-adaptation.md#game-state-reference) |
| **Intensity** | A number from 0 to 1 that decides which parts play. Quiet parts such as Harmony join first, and the busiest, such as Percussion, join last. It decides who plays, not how loud | [Chapter 3](03-sound-and-adaptation.md#understand-adaptive-music) |
| **Vertical and horizontal adaptation** | Vertical: parts fade in and out while the song carries on. Horizontal: the song jumps to another section, or crossfades to another theme | [Chapter 3](03-sound-and-adaptation.md#understand-adaptive-music) |
| **Quantize** | Changes wait for the next beat, bar or four-bar phrase so that they land in time | [Chapter 3](03-sound-and-adaptation.md#change-states-in-the-editor) |
| **Stinger** | A short cue for an event, such as Victory or Item get, played over the music in its key. Each has three versions so it does not repeat exactly | [Chapter 3](03-sound-and-adaptation.md#stingers-and-dialogue) |
| **Duck** | Lowering the music for a moment, for dialogue | [Chapter 3](03-sound-and-adaptation.md#stingers-and-dialogue) |
| **Simulator** | A set of checkboxes on the STATES tab that picks a state the way a game might, to hear the rules at work | [Chapter 3](03-sound-and-adaptation.md#game-simulator-exercise) |

## Files and exports

| Idea | What it is | More |
| --- | --- | --- |
| **Project** | Your editable work: the notes, the sound settings and your notes about it, in one `.SHVLCHCK_SNDTRK_project` file. Keep it | [Chapter 4](04-projects-and-exports.md#create-save-and-reopen) |
| **Project folder** | The first time you save, the editor offers to make a folder for the project. The project's audio, game packs and MIDI start there | [Chapter 4](04-projects-and-exports.md#folders-and-data) |
| **Autosave** | A recovery copy of unsaved work, offered back if the editor closes unexpectedly | [Chapter 4](04-projects-and-exports.md#recover-unsaved-work) |
| **Loop** | A theme that repeats forever. The exported audio holds the intro followed by the part that repeats, with the loop points marked, and a second file holds only the repeating part | [Chapter 4](04-projects-and-exports.md#export-a-wav-or-ogg-mix) |
| **WAV and OGG** | WAV is exact and large. OGG is compressed to about a fifteenth of the size and is fine for music | [Chapter 4](04-projects-and-exports.md#export-a-wav-or-ogg-mix) |
| **Stem** | The audio of one part alone, lined up with the others so that a game can fade them in and out | [Chapter 4](04-projects-and-exports.md#export-a-game-pack) |
| **State mix** | The whole theme as it sounds in one game state | [Chapter 4](04-projects-and-exports.md#export-a-game-pack) |
| **Game pack (`.sndtrk`)** | One file holding everything a game needs: state mixes, stems, stingers, the outro, the break, MIDI, a manifest and a ready-made C# file. You choose what goes in | [Chapter 4](04-projects-and-exports.md#choose-what-goes-in-the-pack) |
| **Manifest** | `manifest.json` in a pack: the tempo, the loop points and every file name. A part left out is listed as `not-included-in-game-pack` | [Chapter 5](05-game-integration.md#what-a-pack-leaves-out) |
| **MIDI** | The notes only, with no sound, for another music program | [Chapter 4](04-projects-and-exports.md#midi-export-and-import) |

## Three ways to play the music in a game

| Way | In short | More |
| --- | --- | --- |
| **Live** (`SoundtrackPlayer`) | The game makes the music as it plays, so it can change anything at any time. Costs processor time | [Chapter 5](05-game-integration.md#integrate-live-synthesis-in-a-monogame-game) |
| **Stems** (`StemPlayer`) | The game plays a game pack, fading stems in and out. Cheap, and the music is fixed | [Chapter 5](05-game-integration.md#play-pre-rendered-stems) |
| **Plain audio** | The game plays the exported loop files with its own audio system | [Chapter 5](05-game-integration.md#choose-a-playback-strategy) |

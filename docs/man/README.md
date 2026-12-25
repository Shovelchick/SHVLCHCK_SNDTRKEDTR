# SHVLCHCK Soundtrack Editor manual

**Version:** 0.9.13.0 · **Product:** SHVLCHCK Soundtrack Editor (SHVLCHCK_SNDTRKEDTR) · **Updated 25 December 2026**

This manual covers the desktop soundtrack editor, music production workflow, adaptive audio
runtime, and integration into a MonoGame game. It describes the implementation at the source
baseline above, rather than the original phased design. No prior music theory knowledge is
required for the editor; the integration guide assumes familiarity with C# and MonoGame.

## Contents

| Chapter | Topics |
| --- | --- |
| [Key ideas](concepts.md) | Seeds, genres, styles, parts, sections, mood, states, stingers, loops, stems and packs, explained in plain words |
| [1. Installation and first soundtrack](01-getting-started.md) | Requirements, build, launch, editor layout, quick start |
| [2. Composition and editing](02-composing.md) | Templates, genres, styles, seeds, song controls, mood, remix, variations, piano roll, waveform |
| [3. Sound and adaptive music](03-sound-and-adaptation.md) | Mixer, SoundFonts, states, intensity, sections, stingers, simulator |
| [4. Projects and exports](04-projects-and-exports.md) | Save, recovery, file formats, packs, batch export, MIDI, loops, ownership |
| [5. Game integration](05-game-integration.md) | Packages, sample game, runtime lifecycle, API, project playback, stems, custom state |
| [6. Reference and troubleshooting](06-reference.md) | Settings, shortcuts, diagnostics, architecture, limitations, verification |
| [Screenshot guide](screenshots.md) | How the pictures in this manual were made, and how to retake them |

## Which workflow should I use?

| Goal | Recommended path |
| --- | --- |
| Hear a new theme quickly | Choose a template; press Play; adjust a seed or genre. |
| Compose and refine a soundtrack | Save a project; adjust the mixer and mood; lock parts and vary notes. |
| Create music for a game without the runtime | Export WAV loops or an OGG/WAV game pack. |
| Make music react to gameplay in real time | Integrate `SoundtrackPlayer` and `SoundtrackOutput`. |
| Reduce synthesis CPU use | Export a WAV game pack and use `StemPlayer`. |
| Continue editing in a DAW | Export MIDI for notes; export audio for the actual sound. |

## What the engine does

The engine creates a structured song from a seed and a genre, then uses a style to turn its
notes into sound. The runtime can bring in or fade out individual musical roles as gameplay
changes, move between sections, crossfade themes, and play a key-aware musical cue (stinger).
The editor and game libraries share the data model and rendering components.

The current engine is not a general-purpose digital audio workstation (DAW): it does not
offer arbitrary audio track recording, multitrack sample editing, a plugin host, or an
unrestricted song timeline. See [limitations](06-reference.md#known-limitations).

**New to the editor?** Read [Key ideas](concepts.md) first: it explains the words the editor and this
manual use. Then follow the quick start in [chapter 1](01-getting-started.md).

**About the illustrations:** every picture in this manual is a real capture of the editor window at
versions 0.9.12.0 and 0.9.13.0 (the title bar shows which), taken on Windows 11 with a sample project, in `images/`. They show the editor at its
default window size. Your window may differ a little in size, and a picture shows one moment of a
program that is playing music. The [screenshot guide](screenshots.md) says how they were made.

---

Repository references: [project README](../../README.md), [architecture and phased plan](../ARCHITECTURE.md),
[package notes](../../src/PACKAGE.md), [license](../../LICENSE), [third-party notices](../../THIRD-PARTY-NOTICES.md).

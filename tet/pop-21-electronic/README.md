# pop-21-electronic

A game pack made with SHVLCHCK Soundtrack Editor 0.4.0. It has everything your game needs to play this music.

## What is in this pack

| Path | What it is |
| --- | --- |
| `manifest.json` | Describes the pack: tempo, loop points and the name of every file |
| `states/` | One mix for each game state: exploration, combat, low health |
| `stems/` | One file for each part (drums, bass, harmony, melody, percussion), to fade in and out |
| `stingers/` | Short sounds for events: Victory, LevelUp, GameOver, ItemGet, QuestComplete, Danger, BossAppears, Discovery, Checkpoint, PlayerDeath, LowTime, PuzzleSolved, AreaEntered |
| `outro.*` | The ending, to play when the music should finish |
| `song.mid` | The song as MIDI, for a DAW |
| `README.md` | This file |

## Playing it

The audio in this pack is Ogg Vorbis, which SHVLCHCK's own stem player cannot read. Export the pack again with
**WAV** chosen on the FILES tab to get a C# file for MonoGame. To use these files in another engine, 
read the next section.

## Looping, for any engine

Every mix and stem is stereo at 48000 Hz and the same length. It holds the intro and then two passes of the loop. 
Play from the start, and when you reach frame 3766154 go back to frame 1993846. 
The tempo is 104 BPM, 4/4, so a bar is 110769 frames. 
Change state on a bar line. Ogg files also carry `LOOPSTART` and `LOOPLENGTH` tags.

## The music is yours

The authors claim no rights in the music you create with SHVLCHCK_SNDTRKEDTR and request no royalties or attribution for it.

Imported MIDI, samples and SoundFonts retain their licenses. Ensure you have rights to use and distribute them.

The engine code is Apache 2.0 licensed; see the repository license and third-party notices when distributing code or dependencies.

The ownership notice is not a guarantee of copyright protection for machine-generated output in every jurisdiction.

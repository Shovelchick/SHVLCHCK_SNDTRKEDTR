<div align="center">

  <img src=".github/logo/SHVLCHCK_SNDTRKEDTR.jpg" alt="SHVLCHCK_SNDTRKEDTR">

  <br>

  ![VERSION](https://img.shields.io/badge/Version-0.3.2-teal?style=for-the-badge)<br>
  <br>
  ![.NET](https://img.shields.io/badge/.NET-11.0-purple?style=flat-square)&nbsp;&nbsp;
  ![LANGUAGE](https://img.shields.io/badge/Language-C%23-blue?style=flat-square)&nbsp;&nbsp;
  ![FRAMEWORK](https://img.shields.io/badge/Framework-MonoGame-orange?style=flat-square)&nbsp;&nbsp;
  ![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20MacOS-lightgrey?style=flat-square)&nbsp;&nbsp;
  ![VIBECODED](https://img.shields.io/badge/VIBE_CODED-pink?style=flat-square)

</div>

**SHVLCHCK_SNDTRKEDTR** · version 0.3.2

A game soundtrack editor and runtime in MonoGame, .NET 11 and C#. It composes a theme from a seed and adapts it to what the game is doing.

All six planned phases are in place: four genres (adventure, classical, rock, pop) in three styles (chiptune, electronic, and realistic through your own SoundFont); a mixer with volume, pan, mute, solo, reverb and echo; a five-band equalizer for each part and the whole mix; presets; five layers and three game states that change on the bar; crossfades between themes, stingers, ducking and beat events; project files with undo, redo and autosave; live tempo and octave; mood sliders for energy, tension and brightness; simple, complex, slower and sadder remixes; new variations that keep locked parts and bars; a piano roll for editing notes, a waveform view and a live waveform; WAV and OGG export with loop points; game packs with stems and stingers; MIDI export and import; stem playback for low CPU budgets; templates and a black-and-white interface that is never wider than 1080 points; and NuGet packages for the runtime.

No SoundFont is included. Peaks are soft-clipped rather than run through a look-ahead limiter, echo and drive do not apply to SoundFont parts, and single-sample import is not built yet.

## Run it

```powershell
dotnet run --project src/SHVLCHCK.Soundtrack.Editor
```

```powershell
dotnet run --project samples/SampleGame
```

```powershell
dotnet test --solution SHVLCHCK.Soundtrack.slnx
```

## Use it in a game

Reference `SHVLCHCK.Soundtrack.MonoGame`.

```csharp
var music = new SoundtrackPlayer();
var output = new SoundtrackOutput(music.Render);
music.Play(AdventureComposer.Compose(seed: 1));

music.SetState(GameState.Combat);   // takes effect on the next bar
music.SetIntensity(0.7f);
music.GoTo(SectionKind.B);           // at the next four bar phrase
music.Stinger(StingerKind.Victory);  // on the next beat, in the current key
music.Duck();                        // make room for dialogue
music.Play(otherSong, sound: Sound.Of("Electronic")); // crossfades in on the next bar
music.Revise(Arranger.Arrange(song, new Mood(Tension: 1)).Song); // new mood on the next bar
music.End();                         // outro, then silence

music.Event += e => { };             // beats, sections, states, stingers, end

music.Update();                      // once per frame, raises events
output.Update();                    // once per frame
output.Dispose();                   // on exit
```

## Your music is yours

Music you create with SHVLCHCK Soundtrack Editor is yours. Its authors claim no rights to it and ask for no royalties or credit. Samples, SoundFonts and MIDI files that you import keep their own licenses.

## More

- [Architecture and plan](docs/ARCHITECTURE.md)
- [Third-party notices](THIRD-PARTY-NOTICES.md)

## Playing an exported pack on a slow machine

`StemPlayer` plays the WAV stems of a game pack (a `.sndtrk` file, which is a compressed folder) instead of synthesising. States still fade layers; tempo, key and notes are fixed.

```csharp
var stems = StemPlayer.Load("theme.sndtrk"); // or the folder of an unpacked pack
var output = new SoundtrackOutput(stems.Render);
stems.SetState(GameState.Combat); // on the next bar
```

## Using it in your game

```powershell
dotnet pack SHVLCHCK.Soundtrack.slnx -c Release -o artifacts
```

Add the `artifacts` folder as a NuGet source, then reference `SHVLCHCK.Soundtrack.MonoGame` next to your platform's MonoGame package. See [src/PACKAGE.md](src/PACKAGE.md). The packages are not published yet; they are licensed under Apache 2.0.

## Keyboard and accessibility

Every control is reachable with Tab and the arrow keys. F5 plays, F6 stops, F1 to F3 switch game state, and Ctrl+S, Ctrl+Z and Ctrl+Y save, undo and redo. The Options button (gear, upper right) sets tooltips and the folders for projects, exported audio, game packs and MIDI files. Screen readers are not supported: the UI library draws its own controls and exposes nothing to them.

## Platforms

Tested on Windows 11 only. The CI workflow builds and tests on Windows, Ubuntu and macOS once pushed. An iOS library using the packages compiles but has not run. An Android build fails on this machine inside MonoGame 3.8.6.1 itself (its OpenAL package carries Linux libraries the Android build rejects), with or without this engine. Consoles are untested; where the dedicated audio stream is unavailable, `SoundtrackOutput` falls back to MonoGame's own, which needs `Update` every frame.

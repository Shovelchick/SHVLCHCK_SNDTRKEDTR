# SHVLCHCK_SoundEngine

A game soundtrack engine in MonoGame, .NET 11 and C#. It composes a theme from a seed and adapts it to what the game is doing.

Phases 1 to 4 are in place: four genres (adventure, classical, rock, pop) in three styles (chiptune, electronic, and realistic through your own SoundFont); a mixer with volume, pan, mute, solo, reverb and echo; presets; five layers and three game states that change on the bar; crossfades between themes, stingers, ducking and beat events; project files with undo, redo and autosave; live tempo and octave; mood sliders for energy, tension and brightness; simple, complex, slower and sadder remixes; new variations that keep locked parts and bars; a piano roll for editing notes and a waveform view; and WAV export with loop points.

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

Music you create with SHVLCHCK Soundtrack Engine is yours. The engine's authors claim no rights to it and ask for no royalties or credit. Samples, SoundFonts and MIDI files that you import keep their own licenses.

## More

- [Architecture and plan](docs/ARCHITECTURE.md)
- [Third-party notices](THIRD-PARTY-NOTICES.md)

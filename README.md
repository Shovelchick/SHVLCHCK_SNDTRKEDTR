# SHVLCHCK_SoundEngine

A game soundtrack engine in MonoGame, .NET 11 and C#. It composes a theme from a seed and adapts it to what the game is doing.

Phase 1 is in place: a chiptune adventure theme with drums, bass, harmony, melody and combat percussion, three game states that change on the bar, live tempo and octave, and WAV export with loop points.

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

output.Update();                    // once per frame
output.Dispose();                   // on exit
```

## Your music is yours

Music you create with SHVLCHCK Soundtrack Engine is yours. The engine's authors claim no rights to it and ask for no royalties or credit. Samples, SoundFonts and MIDI files that you import keep their own licenses.

## More

- [Architecture and plan](docs/ARCHITECTURE.md)
- [Third-party notices](THIRD-PARTY-NOTICES.md)

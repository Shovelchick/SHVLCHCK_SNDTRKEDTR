❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/RepositoryTemplate-336x220.png" alt="Repository Template">

  <h1>Frequently Asked Questions</h1>

</div>

**Does it need a SoundFont?** No. The five synthesised styles (chiptune, electronic, soft pads, retro synth, handheld) need nothing else. The Realistic style plays through a `.sf2` file you provide; without one it uses a plain synthesised fallback. No SoundFont is included.

**Does the same seed always give the same music?** Yes, for the same seed, genre and style.

**Where does the editor keep my files?** In folders beside the program (`config`, `Project`, `soundtracks`, `sndtrk`, `midi`, `autosave`). It writes nothing to your user profile. Options can point the project, audio, pack, MIDI and recovery folders elsewhere. Put the program in a folder you can write to.

**What is the difference between a project, an export and a game pack?** A project (`.SHVLCHCK_SNDTRK_project`) is your work, which you can reopen and edit. An export is WAV, OGG or MIDI for use elsewhere. A game pack (`.sndtrk`) is a zip with one mix per game state, one stem per part, stingers, the outro, the break, `manifest.json`, a README and a ready-to-paste `SoundtrackSetup.cs`.

**Do my old projects still open?** Yes. Older `.shvlproj` files load and older schemas are upgraded. Projects are saved as schema 5, which rejects unknown fields. Keep a copy of an old project if you may want to open it in an older editor.

**Can I leave things out of a game pack?** Yes. **Export game pack** opens a panel where you choose each state's mix, each part's stem, each stinger, the outro, the break, the MIDI file and the C# file. What you leave out is named in `manifest.json` and in the pack's README, and the library copes with it: a missing stinger or break does nothing and a missing part is silent.

**WAV or OGG for a game pack?** OGG is much smaller on disk. The stem player decodes it when the pack loads, so loading takes a moment (use a loading screen) and the decoded music takes the same memory as a WAV pack.

**Does it need NAudio, NVorbis or ImGui?** No. They were replaced by the project's own code in 0.9.2.0 to 0.9.4.0. A game using a pack needs no `NAudio.*.dll`. MonoGame still brings NVorbis, SDL and OpenAL itself; see [NOTICES](NOTICES.md).

**How do I use a pack in my game?** See "Use a game pack in a MonoGame game" in the [README](../README.md) and the [manual](man/05-game-integration.md).

**Is there a NuGet package?** Not yet. Add a project reference to `src/SHVLCHCK.Soundtrack.MonoGame`, or build the packages with `dotnet pack`. See [src/PACKAGE.md](../src/PACKAGE.md).

**Does it run on a Mac?** The editor is built for Windows and macOS and starts there when published as a single file, but the new interface has not been reported as tested on a Mac. How the macOS app will be shipped is undecided. See [Known issues](KNOWN-ISSUES.md).

**Does it work with a screen reader?** No. The editor draws its own controls and exposes nothing to screen readers. Every control is reachable with Tab and the arrow keys.

**What does closing the editor during an export do?** It waits up to a minute for the export to finish. WAV and OGG files get their real names only when complete, so you do not end up with a half-written file.

**Why do versions jump from 0.4.0 to 0.9.0.0?** Releases 0.5.0 to 0.8.x do not exist.

***

❰ [Back to repository main page](../README.md)

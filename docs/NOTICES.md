❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/RepositoryTemplate-336x220.png" alt="Repository Template">

  <h1>Notices</h1>

</div>

Third-party software that ships with, or is brought in by, SHVLCHCK Soundtrack Editor. The project itself is licensed under Apache 2.0 (see [LICENSE](../LICENSE)). A shorter table is in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).

| Component | Version | Use | License |
|-----------|---------|-----|---------|
| [MonoGame](https://github.com/MonoGame/MonoGame) (`MonoGame.Framework.DesktopGL`) | 3.8.6.1 | Window, graphics and audio library, in the editor and the game library | Ms-PL |
| [NVorbis](https://github.com/NVorbis/NVorbis), © Andrew Ward | 0.10.4, brought by MonoGame | Ogg Vorbis reading inside MonoGame | MIT |
| [SDL](https://github.com/libsdl-org/SDL), © Sam Lantinga (`MonoGame.Library.SDL`) | 2.32.10.2, brought by MonoGame | Windowing and input | zlib |
| [OpenAL Soft](https://github.com/kcat/openal-soft) (`MonoGame.Library.OpenAL`) | 1.24.3.4, brought by MonoGame | Audio output | LGPL 2 or later, with portions under BSD 3-Clause |
| [OggVorbisEncoder](https://github.com/SteveLillis/.NET-Ogg-Vorbis-Encoder) | 1.2.2 | OGG export | MIT |
| [Roboto](https://github.com/googlefonts/roboto) 2.138, font file says Copyright 2011 Google Inc. | embedded | Editor fonts (Regular and Bold) | Apache 2.0, see `src/SHVLCHCK.Soundtrack.Editor/Assets/Roboto-LICENSE.txt` |

The test projects also use xunit.v3, xunit.runner.visualstudio and Microsoft.NET.Test.Sdk. They are not part of what ships.

## No longer used

NAudio, NVorbis (as the project's own reader), Dear ImGui and Hexa.NET.ImGui were replaced by the project's own code in 0.9.2.0 to 0.9.4.0 (MIDI files, filters, effects, SoundFont playback, the Ogg Vorbis reader, the user interface and its font reader). They are no longer built or shipped by this project. MonoGame still brings its own copy of NVorbis, listed above.


## Licenses and what they ask for

The full text of each license is in the [licenses](../licenses/) folder of the repository. A build or publish of the editor copies them into a `licenses` folder beside the program, together with `THIRD-PARTY-NOTICES.md`. Ship that folder with the program.

The texts were copied from the NuGet packages (NVorbis, SDL, OpenAL's BSD notice) or from each project's own repository (MonoGame, OggVorbisEncoder, and OpenAL Soft's `COPYING`). Roboto's is the one already embedded in the program. The licenses and versions were checked against the package metadata, the license files and the font file.

- **MIT (NVorbis, OggVorbisEncoder), BSD 3-Clause (parts of OpenAL Soft), Apache 2.0 (Roboto):** a copy of the license and the copyright notice must go with what you distribute.
- **zlib (SDL):** the notice in the source may not be removed. Mentioning SDL in documentation is appreciated, not required.
- **Ms-PL (MonoGame):** keep MonoGame's notices, and distribute compiled code only under a license that is consistent with the Ms-PL.
- **LGPL 2 or later (OpenAL Soft):** the project's README says "LGPL 2 or later (see COPYING)". OpenAL ships as a separate native library, so users can replace it with their own build. Keep it a separate file, and ship the LGPL text and a notice. A single-file publish with `IncludeNativeLibrariesForSelfExtract` packs it inside the program and unpacks it at run time; whether that still lets users replace it is for you to decide, and a normal folder publish is the safer choice. OpenAL Soft's repository also has Apache 2.0 and other texts (for an HRTF data set and pffft); the MonoGame package carries only the BSD notice, so those are not included here.

I am not a lawyer; check with one before a commercial release.

## Your music

Exported music contains none of these. It is synthesised by the engine. A SoundFont you load keeps its own license; none is included.

***

❰ [Back to repository main page](../README.md)

// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Globalization;
using System.Runtime.InteropServices;

// A single-file publish unpacks its native libraries into a temp folder that MonoGame's own
// loader never searches, so load them through the host first. The system then hands the
// already-loaded module back when MonoGame asks for it by name.
var natives = OperatingSystem.IsWindows() ? new[] { "SDL2.dll", "openal.dll", "cimgui.dll" }
    : OperatingSystem.IsMacOS() ? new[] { "libSDL2-2.0.0.dylib", "libopenal.dylib", "cimgui.dylib" }
    : [];
foreach (var native in natives)
    NativeLibrary.TryLoad(native, typeof(SHVLCHCK.Soundtrack.Editor.EditorGame).Assembly, null, out _);

// "--smoke shot.png [scale]" runs an unattended check of the window, the audio output,
// a button click and every tab.
var smoke = args is ["--smoke", var path, ..] ? path : null;
var look = smoke is not null && args.Length > 2
    ? new SHVLCHCK.Soundtrack.Editor.EditorSettings(float.Parse(args[2], CultureInfo.InvariantCulture))
    : null;
using var game = new SHVLCHCK.Soundtrack.Editor.EditorGame(smoke, look);
game.Run();

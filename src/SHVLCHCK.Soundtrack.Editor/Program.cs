using System.Globalization;

// "--smoke shot.png [scale] [contrast]" runs an unattended check of the window, the audio output,
// a button click and every tab.
var smoke = args is ["--smoke", var path, ..] ? path : null;
var look = smoke is not null && args.Length > 2
    ? new SHVLCHCK.Soundtrack.Editor.EditorSettings(
        float.Parse(args[2], CultureInfo.InvariantCulture), args.Contains("contrast"))
    : null;
using var game = new SHVLCHCK.Soundtrack.Editor.EditorGame(smoke, look);
game.Run();

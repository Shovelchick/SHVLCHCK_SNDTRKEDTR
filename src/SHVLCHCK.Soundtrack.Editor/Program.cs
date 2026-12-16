// "--smoke shot.png" runs an unattended check of the window, the audio output and a button click.
var smoke = args is ["--smoke", var path] ? path : null;
using var game = new SHVLCHCK.Soundtrack.Editor.EditorGame(smoke);
game.Run();

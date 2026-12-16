using Microsoft.Xna.Framework;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>The editor window. It is empty until the phase 1 editor is built.</summary>
internal sealed class EditorGame : Game
{
    public EditorGame()
    {
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720 };
        Window.Title = "SHVLCHCK Soundtrack Engine";
        IsMouseVisible = true;
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(18, 18, 22));
        base.Draw(gameTime);
    }
}

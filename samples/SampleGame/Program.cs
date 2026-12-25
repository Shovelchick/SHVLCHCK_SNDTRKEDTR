// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.MonoGame;
using SHVLCHCK.Soundtrack.Runtime;

using var game = new SampleGame();
game.Run();

/// <summary>
/// The smallest game that uses the runtime. 1 explores, 2 fights, 3 is low health, B changes section,
/// V, L and G play stingers, D ducks, E ends the music, T changes genre, S changes style,
/// Up and Down change intensity, N plays a new theme. The window title shows what is playing.
/// </summary>
internal sealed class SampleGame : Game
{
    private readonly SoundtrackPlayer _music = new();
    private SoundtrackOutput? _output;
    private SpriteBatch _sprites = null!;
    private Texture2D _pixel = null!;
    private KeyboardState _previous;
    private ulong _seed = 1;
    private int _genre, _style;
    private Project _project = null!;
    private float _flash;

    public SampleGame()
    {
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 640, PreferredBackBufferHeight = 360 };
        IsMouseVisible = true;
    }

    protected override void LoadContent()
    {
        _sprites = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
        _output = new SoundtrackOutput(_music.Render);
        // React to the music: here the screen flashes on every beat.
        _music.Event += e => { if (e.Kind == MusicEventKind.Beat) _flash = e.Beat == 1 ? 1f : 0.5f; };
        PlayTheme();
    }

    private void PlayTheme()
    {
        _project = Project.FromSeed(_seed, Catalog.Genres[_genre].Name, Catalog.Styles[_style].Name);
        var arrangement = _project.Arrange();
        _music.Play(arrangement.Song, bpm: _project.Tempo * arrangement.TempoScale, sound: Sound.From(_project, cutoff: arrangement.Cutoff));
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState();
        bool Pressed(Keys key) => keys.IsKeyDown(key) && _previous.IsKeyUp(key);

        if (Pressed(Keys.D1)) _music.SetState(GameState.FromProject(_project, "exploration"));
        if (Pressed(Keys.D2)) _music.SetState(GameState.FromProject(_project, "combat"));
        if (Pressed(Keys.D3)) _music.SetState(GameState.FromProject(_project, "low health"));
        if (Pressed(Keys.Up)) _music.SetIntensity(_music.Status.Intensity + 0.1f);
        if (Pressed(Keys.Down)) _music.SetIntensity(_music.Status.Intensity - 0.1f);
        if (Pressed(Keys.N)) { _seed++; PlayTheme(); }
        if (Pressed(Keys.T)) { _genre = (_genre + 1) % Catalog.Genres.Count; PlayTheme(); }
        // Realistic is left out: this sample ships no SoundFont.
        if (Pressed(Keys.S)) { _style = (_style + 1) % 2; PlayTheme(); }
        if (Pressed(Keys.B)) _music.GoTo(_music.Status.Section == SectionKind.B ? SectionKind.A : SectionKind.B);
        if (Pressed(Keys.V)) _music.Stinger(StingerKind.Victory);
        if (Pressed(Keys.L)) _music.Stinger(StingerKind.LevelUp);
        if (Pressed(Keys.G)) _music.Stinger(StingerKind.GameOver);
        if (Pressed(Keys.D)) _music.Duck();
        if (Pressed(Keys.E)) _music.End();
        _previous = keys;

        _output?.Update();
        _music.Update();
        _flash = Math.Max(0, _flash - 4 * (float)gameTime.ElapsedGameTime.TotalSeconds);
        var status = _music.Status;
        Window.Title = $"{status.State} | bar {status.Bar} beat {status.Beat} | {Catalog.Genres[_genre].Name}, {Catalog.Styles[_style].Name} | keys 1 2 3 B V L G D E N T S, Up, Down";
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var status = _music.Status;
        GraphicsDevice.Clear(status.State switch
        {
            "combat" => new Color(70, 20, 20),
            "low health" => new Color(30, 10, 40),
            _ => new Color(15, 45, 35),
        });

        // One column per layer; its height is the layer's current volume.
        _sprites.Begin();
        _sprites.Draw(_pixel, new Rectangle(0, 0, 640, 8), Color.White * _flash);
        for (var i = 0; i < status.LayerGains.Count; i++)
        {
            var height = 12 + (int)(status.LayerGains[i] * 240);
            _sprites.Draw(_pixel, new Rectangle(70 + i * 105, 310 - height, 80, height), Color.White * 0.8f);
        }
        _sprites.End();
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _output?.Dispose();
        _output = null;
    }
}

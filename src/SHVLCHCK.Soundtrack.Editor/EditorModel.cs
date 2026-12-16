using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Export;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>The editor's state and actions, with no UI code.</summary>
internal sealed class EditorModel
{
    private GameState _requested = GameState.Exploration;

    public SoundtrackPlayer Player { get; } = new();

    public Song Song { get; private set; } = AdventureComposer.Compose(1);

    public int Tempo { get; private set; }

    public int Octave { get; private set; }

    public string Message { get; private set; } = "";

    public EditorModel() => Tempo = Song.Bpm;

    public void Generate(ulong seed)
    {
        Song = AdventureComposer.Compose(seed);
        Tempo = Song.Bpm;
        if (Player.Status.Playing) Player.Play(Song);
        Message = "";
    }

    public void Play()
    {
        Player.Play(Song);
        Player.SetTempo(Tempo);
    }

    public void Stop() => Player.Stop();

    public void SetState(GameState state)
    {
        _requested = state;
        Player.SetState(state);
    }

    public void SetTempo(int bpm)
    {
        Tempo = bpm;
        Player.SetTempo(bpm);
    }

    public void SetOctave(int octaves)
    {
        Octave = octaves;
        Player.SetOctave(octaves);
    }

    /// <summary>Exports the mix of the last chosen state at the current tempo and octave.</summary>
    public void Export()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "SHVLCHCK Soundtrack Engine");
        var name = $"adventure-{Song.Seed}-{_requested.Name.Replace(' ', '-')}";
        try
        {
            var files = WavExporter.Export(Song, _requested, folder, name, Tempo, Octave);
            Message = $"Saved {Path.GetFileName(files.FullPath)} and {Path.GetFileName(files.LoopPath)} in {folder}";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Message = $"Export failed: {e.Message}";
        }
    }
}

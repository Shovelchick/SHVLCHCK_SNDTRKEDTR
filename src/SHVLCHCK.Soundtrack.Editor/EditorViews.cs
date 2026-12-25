// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Diagnostics;
using System.Numerics;
using Hexa.NET.ImGui;
using SHVLCHCK.Soundtrack.Audio;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Export;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>The tabs for shaping the music: mood and remixes, and the notes themselves.</summary>
internal sealed partial class EditorGame
{
    private static readonly string[] PitchNames = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];

    private Mood _mood;
    private bool _moodHeld;
    private SectionKind _shown = SectionKind.A;
    // The parts shown on the EDIT tab. Clicks change the one ticked last, so it is clear which is being edited.
    private readonly List<Role> _shownParts = [Role.Melody];

    private Role _part => _shownParts[^1];

    private void ShapePanel()
    {
        var project = _model.Project;
        Section("Mood");
        if (!_moodHeld) _mood = project.Mood;
        float energy = _mood.Energy, tension = _mood.Tension, brightness = _mood.Brightness;
        var released = false;
        _moodHeld = false;
        void Slider(string label, ref float value)
        {
            ImGui.SetNextItemWidth(420);
            ImGui.SliderFloat(label, ref value, -1, 1, "%.2f");
            _moodHeld |= ImGui.IsItemActive();
            released |= ImGui.IsItemDeactivatedAfterEdit();
        }
        Slider("Energy", ref energy);
        Tip("Tempo, loudness and how busy the drums are.");
        Slider("Tension", ref tension);
        Tip("Held chords at one end, driving bass and sevenths at the other.");
        Slider("Brightness", ref brightness);
        Tip("Minor and muffled, or major and open.");
        _mood = new Mood(energy, tension, brightness);
        if (released) _model.SetMood(_mood);
        if (ImGui.Button("Reset mood")) _model.SetMood(default);
        Tip("Put energy, tension and brightness back to the middle.");
        ImGui.Text($"Plays at {_model.PlayingTempo:0} BPM in {PitchNames[project.Song.Tonic]} {_model.Arranged.Song.Mode}");

        Section("Remix");
        Remix[] remixes = [Remix.Simple, Remix.Complex, Remix.Slower, Remix.Faster, Remix.Sadder,
            Remix.Happier, Remix.HalfTime, Remix.Swing, Remix.Muffled];
        foreach (var remix in remixes)
        {
            var on = project.Remix.HasFlag(remix);
            if (ImGui.Checkbox(remix == Remix.HalfTime ? "Half-time" : remix.ToString(), ref on)) _model.ToggleRemix(remix);
            Tip(remix switch
            {
                Remix.Simple => "Play fewer notes and keep it plain.",
                Remix.Complex => "Add more notes and more movement.",
                Remix.Slower => "Slow the song down. Faster turns it off.",
                Remix.Faster => "Speed the song up, for timers and chases. Slower turns it off.",
                Remix.Happier => "Switch to major, play a little faster and raise the melody. Sadder turns it off.",
                Remix.HalfTime => "Play the drums at half speed while the tempo stays the same.",
                Remix.Swing => "Delay the off-beats for a shuffled feel.",
                Remix.Muffled => "Cut the high frequencies, for pause menus and underwater scenes.",
                _ => "Make the song softer and more sorrowful. Happier turns it off.",
            });
            if (remix != Remix.Faster && remix != Remix.Muffled) ImGui.SameLine(0, 20);
        }

        Section("New variation");
        ImGui.Text("Keep these parts:");
        foreach (var role in Enum.GetValues<Role>())
        {
            ImGui.SameLine();
            var locked = _model.Project.Locks.Part(role);
            ImGui.PushStyleColor(ImGuiCol.Text, PartColor(role));
            if (ImGui.Checkbox($"{role.Label()}##lock", ref locked)) _model.ToggleLock(role);
            ImGui.PopStyleColor();
            Tip($"Keep the {role.Label().ToLowerInvariant()} part exactly as it is when you make a new variation.");
        }
        if (ImGui.Button("Vary the rest")) _model.Vary((ulong)Random.Shared.Next(1_000_000));
        Tip("Write new versions of the parts that are not kept.");
        ImGui.TextDisabled("Key, tempo and chords stay. Bars can be locked on the EDIT tab.");
    }

    private void NotesPanel(PlayerStatus status)
    {
        foreach (var kind in Song.Order)
        {
            if (ImGui.RadioButton(kind.ToString(), _shown == kind)) _shown = kind;
            Tip($"Show the {kind} section.");
            ImGui.SameLine();
        }
        ImGui.NewLine(); // seven parts and six sections do not fit one line of a 1080-wide window
        foreach (var role in Enum.GetValues<Role>())
        {
            ImGui.PushStyleColor(ImGuiCol.Text, PartColor(role));
            var on = _shownParts.Contains(role);
            if (ImGui.Checkbox($"{role.Label()}##show", ref on)) ShowPart(role, on);
            ImGui.PopStyleColor();
            Tip($"Show the {role.Label().ToLowerInvariant()} notes. The part ticked last is the one that clicks change.");
            ImGui.SameLine();
        }
        ImGui.NewLine();

        if (_model.CanEditNotes)
            ImGui.TextDisabled($"Click to add or remove a note in {_part.Label()}, the part ticked last. Click a bar number to lock that bar.");
        else
        {
            ImGui.TextDisabled("Showing the mood or remix version.");
            ImGui.SameLine();
            if (ImGui.Button("Keep it and edit")) _model.KeepArrangement();
            Tip("Make this version the song, so its notes can be edited.");
        }

        PianoRoll(status);
    }

    // Ticking a part shows it and makes it the one that clicks change; unticking keeps at least one part shown.
    private void ShowPart(Role role, bool on)
    {
        _shownParts.Remove(role);
        if (on || _shownParts.Count == 0) _shownParts.Add(role);
    }

    private static bool IsDrums(Role role) => role is Role.Drums or Role.Percussion;

    private void PianoRoll(PlayerStatus status)
    {
        var section = _model.Arranged.Song[_shown];
        var drums = _shownParts.All(IsDrums);
        // Drum parts have a fixed range; others follow their notes with room to add more.
        var pitched = _shownParts.Where(r => !IsDrums(r)).SelectMany(r => section[r].Notes).ToList();
        var low = (pitched.Count > 0 ? pitched.Min(n => n.Pitch) : 60) - 4;
        var high = Math.Max(low + 20, (pitched.Count > 0 ? pitched.Max(n => n.Pitch) : 72) + 4);
        if (drums) (low, high) = (34, 48);
        else if (_shownParts.Any(IsDrums)) (low, high) = (Math.Min(low, 34), Math.Max(high, 48));

        const float Keys = 40, Header = 22, Height = 305;
        var width = ImGui.GetContentRegionAvail().X - Keys;
        var row = Height / (high - low + 1);
        var origin = ImGui.GetCursorScreenPos();
        var grid = origin + new Vector2(Keys, Header);
        var draw = ImGui.GetWindowDrawList();
        float X(double tick) => grid.X + (float)(tick / section.LengthTicks) * width;
        float Y(int pitch) => grid.Y + (high - pitch) * row;

        ImGui.InvisibleButton("roll", new Vector2(Keys + width, Header + Height));
        var clicked = ImGui.IsItemClicked();
        Tip("Click to add or remove a note. Click a bar number to lock that bar.");

        for (var pitch = low; pitch <= high; pitch++)
        {
            var inScale = drums || Music.InScale(pitch, _model.Arranged.Song.Tonic, _model.Arranged.Song.Mode);
            draw.AddRectFilled(new Vector2(grid.X, Y(pitch)), new Vector2(grid.X + width, Y(pitch) + row - 1),
                Colour(inScale ? 0.13f : 0.09f));
            if (!drums && pitch % 12 == _model.Arranged.Song.Tonic)
                draw.AddText(new Vector2(origin.X, Y(pitch) - 3), Colour(0.6f), PitchNames[pitch % 12]);
        }

        for (var step = 0; step <= section.Bars * 16; step += 4)
            draw.AddLine(new Vector2(X(step * Music.TicksPerStep), grid.Y),
                new Vector2(X(step * Music.TicksPerStep), grid.Y + Height), Colour(step % 16 == 0 ? 0.4f : 0.22f));

        for (var bar = 0; bar < section.Bars; bar++)
        {
            var left = new Vector2(X(bar * Music.TicksPerBar) + 1, origin.Y);
            var right = new Vector2(X((bar + 1) * Music.TicksPerBar) - 1, origin.Y + Header - 3);
            var locked = _model.Project.Locks.Bar(_shown, bar);
            draw.AddRectFilled(left, right, locked ? ImGui.GetColorU32(Theme.Accent) : Colour(0.18f));
            draw.AddText(left + new Vector2(6, 1), locked ? ImGui.GetColorU32(Theme.OnAccent) : Colour(0.95f),
                locked ? $"{bar + 1} locked" : $"{bar + 1}");
        }

        // The part being edited is drawn last and solid; the others are a little fainter.
        foreach (var role in _shownParts)
        {
            var colour = PartColor(role);
            if (role != _part) colour.W = 0.6f;
            foreach (var note in section[role].Notes.Where(n => n.Pitch >= low && n.Pitch <= high))
                draw.AddRectFilled(new Vector2(X(note.Start), Y(note.Pitch)),
                    new Vector2(Math.Max(X(note.Start) + 3, X(note.Start + note.Length)), Y(note.Pitch) + row - 1),
                    ImGui.GetColorU32(colour), 2);
        }

        if (status.Playing && status.Section == _shown)
            draw.AddLine(new Vector2(X(status.Position), grid.Y), new Vector2(X(status.Position), grid.Y + Height),
                Colour(0.95f), 2);
        draw.AddRect(grid, grid + new Vector2(width, Height), ImGui.GetColorU32(ImGuiCol.Border), 4f, ImDrawFlags.None, 1f);

        if (!clicked) return;
        var mouse = ImGui.GetMousePos();
        if (mouse.X < grid.X || mouse.X >= grid.X + width) return;
        var tick = (int)((mouse.X - grid.X) / width * section.LengthTicks);
        if (mouse.Y < grid.Y) _model.ToggleLock(_shown, tick / Music.TicksPerBar);
        else _model.ToggleNote(_shown, _part, tick, high - (int)((mouse.Y - grid.Y) / row));
    }

    private void WaveformView(PlayerStatus status)
    {
        // Rendering takes a moment, so it is redone on request rather than on every change.
        if (ImGui.Button(_model.WaveformIsStale ? "Draw" : "Redraw")) _waveform = _model.Waveform();
        Tip("Render the song and draw its loudness over time. It takes a moment.");
        if (_waveform is not { } wave) return;
        if (_model.WaveformIsStale)
        {
            ImGui.SameLine();
            ImGui.TextDisabled("Out of date");
        }

        const float Height = 90;
        var width = ImGui.GetContentRegionAvail().X;
        var origin = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        ImGui.Dummy(new Vector2(width, Height));
        Tip("The loudness of the intro and the loop. The loop starts at the marked line.");
        draw.AddRectFilled(origin, origin + new Vector2(width, Height), Colour(0.11f));
        for (var x = 0; x < (int)width; x++)
        {
            var peak = wave.Peaks[(int)(x / width * wave.Peaks.Length)] * Height / 2;
            draw.AddLine(origin + new Vector2(x, Height / 2 - peak), origin + new Vector2(x, Height / 2 + peak + 1),
                ImGui.GetColorU32(Theme.Accent));
        }

        var loop = width * wave.LoopStart;
        draw.AddLine(origin + new Vector2(loop, 0), origin + new Vector2(loop, Height), Colour(0.6f));
        draw.AddText(origin + new Vector2(loop + 4, 2), Colour(0.7f), "Loop starts");
        draw.AddRect(origin, origin + new Vector2(width, Height), ImGui.GetColorU32(ImGuiCol.Border), 4f, ImDrawFlags.None, 1f);

        if (!status.Playing || status.Section is SectionKind.Outro or SectionKind.Break) return;
        var song = _model.Arranged.Song;
        var before = status.Section == SectionKind.Intro ? 0 : song.Intro.LengthTicks + song.LoopOffset(status.LoopStep);
        var total = song.Intro.LengthTicks + song.LoopLengthTicks;
        var at = width * (float)((before + status.Position) / total);
        draw.AddLine(origin + new Vector2(at, 0), origin + new Vector2(at, Height), Colour(0.95f), 2);
    }

    // The color of each part, in every place the part is named or drawn, from config/editor.json. The master is white.
    private static Vector4 PartColor(Role role) => Config.Color(role);

    private static uint Colour(float grey) => ImGui.GetColorU32(new Vector4(grey, grey, grey * 1.08f, 1));
}

internal sealed partial class EditorGame
{
    private string _midiPath = "";

    private void FilesPanel(PlayerStatus status)
    {
        Section("Waveform: intro and loop");
        WaveformView(status);
        if (!ImGui.BeginTable("files", 2, ImGuiTableFlags.SizingStretchSame)) return;

        ImGui.TableNextColumn();
        Section("Audio");
        foreach (var format in Enum.GetValues<AudioFormat>())
        {
            if (ImGui.RadioButton(format.ToString().ToUpperInvariant(), _model.Format == format)) _model.Format = format;
            Tip($"Save exported audio as {format.ToString().ToUpperInvariant()}.");
            ImGui.SameLine();
        }
        ImGui.NewLine();
        var chosen = _model.Format.ToString().ToUpperInvariant();
        if (ImGui.Button($"Export {chosen}")) _model.Export();
        Tip($"Save the current game state's mix as a {chosen} file, with a version that loops.");
        FolderLine(_model.WavFolder, "audio");

        Section("Game pack");
        ImGui.BeginDisabled(_model.Job is not null);
        if (ImGui.Button("Export game pack")) _model.ExportPack();
        Tip("Save everything a game needs from this theme in one compressed .sndtrk file.");
        ImGui.SameLine();
        if (ImGui.Button("Export all saved projects")) _model.ExportAllPacks();
        Tip("Save a game pack for every project in the projects folder.");
        ImGui.EndDisabled();
        FolderLine(_model.PackFolder, "pack");
        ImGui.TextWrapped("A pack has a mix for each game state, a stem for each part, the stingers, the outro, " +
            "a MIDI file and a manifest. Low-CPU playback needs WAV stems.");

        ImGui.TableNextColumn();
        Section("MIDI");
        if (ImGui.Button("Export MIDI")) _model.ExportMidi();
        Tip("Save the song as a MIDI file.");
        FolderLine(_model.MidiFolder, "midi");
        ImGui.Spacing();
        ImGui.SetNextItemWidth(-1);
        ImGui.InputText("##midi", ref _midiPath, 500);
        Tip("The full path of a .mid file to import.");
        ImGui.BeginDisabled(_dialog is not null);
        if (ImGui.Button("Browse...##midi"))
            BrowseInto("Choose a MIDI file", _midiPath, ".mid", "MIDI file", path => _midiPath = path);
        Tip("Choose a .mid file on this computer.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button("Import")) _model.ImportMidi(_midiPath.Trim().Trim('"'));
        Tip("Replace the song with the notes in this MIDI file.");
        ImGui.TextWrapped("Paste the full path of a .mid file to import it. It is read as 4/4, " +
            "and its key and chords are estimated.");

        Section("SoundFont");
        ImGui.SetNextItemWidth(-1);
        ImGui.InputText("##soundfont", ref _soundFont, 500);
        Tip("The full path of a .sf2 SoundFont file.");
        ImGui.BeginDisabled(_dialog is not null);
        if (ImGui.Button("Browse...##soundfont"))
            BrowseInto("Choose a SoundFont", _soundFont, ".sf2", "SoundFont", path => _soundFont = path);
        Tip("Choose a .sf2 file on this computer.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button("Load")) _model.SetSoundFont(_soundFont.Trim().Trim('"'));
        Tip("Use this SoundFont for the Realistic style.");
        ImGui.TextWrapped(_model.Project.SoundFont is { } font
            ? $"Using {font}"
            : "The Realistic style plays through a SoundFont. Paste the full path of a .sf2 file. None is included, and each has its own license.");
        ImGui.EndTable();
    }

    // Where an export goes, with a button that opens the folder.
    private void FolderLine(string folder, string id)
    {
        ImGui.PushTextWrapPos(0);
        ImGui.TextDisabled($"Saved in {Path.GetFullPath(folder)}");
        ImGui.PopTextWrapPos();
        if (ImGui.Button($"Open folder##{id}")) OpenFolder(folder);
        Tip("Show this folder in the file manager.");
    }

    private void OpenFolder(string folder)
    {
        try
        {
            folder = Path.GetFullPath(folder);
            Directory.CreateDirectory(folder);
            var info = OperatingSystem.IsWindows()
                ? new ProcessStartInfo(folder) { UseShellExecute = true }
                : new ProcessStartInfo(OperatingSystem.IsMacOS() ? "open" : "xdg-open") { ArgumentList = { folder } };
            Process.Start(info)?.Dispose();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException
            or System.ComponentModel.Win32Exception)
        {
            _model.Tell($"Could not open {folder}: {e.Message}");
        }
    }

    private int _eqRow;
    private readonly bool[] _eqShow = [true, .. new bool[Enum.GetValues<Role>().Length]];

    private void EqualizerPanel()
    {
        var mix = _model.Project.Mix;
        var sampled = _model.Project.EffectiveInstruments.Sampled && _model.Project.SoundFont is not null;
        Role[] roles = Enum.GetValues<Role>();
        string[] names = ["Master", .. roles.Select(role => role.Label())];
        Tone Of(int row) => row == 0 ? mix.Master : mix[roles[row - 1]].Eq;

        Vector4 RowColor(int row) => row == 0 ? Vector4.One : PartColor(roles[row - 1]);
        void Apply(int row, Tone tone) => _model.SetMix(row == 0
            ? mix with { Master = tone }
            : mix.With(roles[row - 1], mix[roles[row - 1]] with { Eq = tone }));

        Section("Response");
        List<(int Row, Tone Tone, string Name, Vector4 Colour, bool Editable)> curves = [];
        for (var row = 0; row < names.Length; row++)
            if (_eqShow[row]) curves.Add((row, Of(row), names[row], RowColor(row), row == 0 || !sampled));
        if (EqualizerCurve(curves) is { } edit) Apply(edit.Row, edit.Tone);

        Section("Bands");
        if (ImGui.BeginTable("equalizer", Tone.Bands + 3, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg
            | ImGuiTableFlags.NoSavedSettings))
        {
            var scale = ImGui.GetFontSize() / 16;
            ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, 80 * scale);
            ImGui.TableSetupColumn("Part", ImGuiTableColumnFlags.WidthFixed, 110 * scale);
            foreach (var name in Equalizer.Names) ImGui.TableSetupColumn(name, ImGuiTableColumnFlags.WidthStretch, 1);
            ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, 70 * scale);
            ImGui.TableHeadersRow();
            for (var row = 0; row < names.Length; row++)
            {
                var (tone, before) = (Of(row), Of(row));
                ImGui.PushID(row);
                ImGui.TableNextColumn();
                var show = _eqShow[row];
                if (ImGui.Checkbox("SHOW", ref show)) _eqShow[row] = show;
                Tip($"Draw the {names[row].ToLowerInvariant()} curve in the response above.");
                ImGui.TableNextColumn();
                ImGui.PushStyleColor(ImGuiCol.Text, RowColor(row));
                if (ImGui.Selectable(names[row], _eqRow == row))
                {
                    // The row to drag on the curve. It is drawn, too.
                    _eqRow = row;
                    _eqShow[row] = true;
                }
                ImGui.PopStyleColor();
                Tip(row == 0
                    ? "The whole mix. Click to see its response above."
                    : $"The {names[row].ToLowerInvariant()} part. Click to see its response above.");
                ImGui.BeginDisabled(row > 0 && sampled);
                ImGui.PushStyleColor(ImGuiCol.SliderGrab, RowColor(row));
                ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, RowColor(row));
                for (var band = 0; band < Tone.Bands; band++)
                {
                    ImGui.TableNextColumn();
                    ImGui.SetNextItemWidth(-1);
                    var gain = tone[band];
                    if (ImGui.SliderFloat($"##band{band}", ref gain, -Tone.MaxGain, Tone.MaxGain, "%.1f dB"))
                        tone = tone.With(band, gain);
                    Tip($"Raise or lower the sound around {Equalizer.Names[band]}, in decibels.");
                }
                ImGui.PopStyleColor(2);
                ImGui.TableNextColumn();
                if (ImGui.Button("Flat")) tone = default;
                Tip("Put every band back to zero.");
                ImGui.EndDisabled();
                ImGui.PopID();
                if (tone == before) continue;
                Apply(row, tone);
            }
            ImGui.EndTable();
        }
        ImGui.TextWrapped(sampled
            ? "A SoundFont plays every part through one sampler, so only the master equalizer works while one is in use."
            : "The master equalizer shapes the whole mix, after the reverb and echo. A part's own equalizer is applied before its pan and effects.");
    }

    private int _eqDragRow = -1;
    private float _eqDragOffset;
    private int _eqDragBand;
    private const float EqRange = 15;

    // The effect of equalizer settings on every pitch, from low on the left to high on the right, one curve for each
    // part that is shown. The dots are the setting and the curve passes through them. A curve is dragged up or down: the dot
    // nearest where it was picked up follows the pointer and the others stay where they are. Double-clicking a dot zeroes it.
    private (int Row, Tone Tone)? EqualizerCurve(List<(int Row, Tone Tone, string Name, Vector4 Colour, bool Editable)> curves)
    {
        const float Height = 150, Margin = 8;
        var width = ImGui.GetContentRegionAvail().X;
        var origin = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        ImGui.InvisibleButton("##curve", new Vector2(width, Height));
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        Tip(curves.Count == 0
            ? "Nothing is shown. Tick SHOW on a row below to draw its curve here."
            : "What the equalizer does to each pitch. Drag a curve up or down at any point to change it; double-click a dot to put its band back to zero.");

        float X(float hertz) => origin.X + MathF.Log(hertz / 20) / MathF.Log(1000) * width;
        // The scale has a little room above and below the +-12 dB limit, because the curve can bulge between dots.
        float Y(float decibels) =>
            origin.Y + Height / 2 - Math.Clamp(decibels, -EqRange, EqRange) / EqRange * (Height / 2 - Margin);
        float Decibels(float y) => (origin.Y + Height / 2 - y) / (Height / 2 - Margin) * EqRange;

        var mouse = ImGui.GetMousePos();
        var pointerHertz = 20 * MathF.Pow(1000, Math.Clamp((mouse.X - origin.X) / width, 0, 1));

        // The curve nearest the pointer, within a few points.
        var pointed = -1;
        var nearest = 16f;
        if (hovered || active)
            for (var i = 0; i < curves.Count; i++)
            {
                var distance = MathF.Abs(Y(Equalizer.ResponseDb(curves[i].Tone, pointerHertz)) - mouse.Y);
                if (curves[i].Editable && distance < nearest) (pointed, nearest) = (i, distance);
            }
        if (hovered && ImGui.IsItemActivated() && pointed >= 0)
        {
            (_eqDragRow, _eqRow) = (curves[pointed].Row, curves[pointed].Row);
            // The band nearest the pitch that was picked up, judged on the log scale the curve is drawn on.
            _eqDragBand = Enumerable.Range(0, Tone.Bands)
                .MinBy(band => MathF.Abs(MathF.Log(Equalizer.Frequencies[band] / pointerHertz)));
            _eqDragOffset = curves[pointed].Tone[_eqDragBand] - Decibels(mouse.Y);
        }
        if (!active) _eqDragRow = -1;

        (int Row, Tone Tone)? change = null;
        var dragged = curves.FindIndex(curve => curve.Row == _eqDragRow);
        if (dragged >= 0)
        {
            // The dot is where the curve is at that band's pitch, so the dot goes where the pointer goes.
            var wanted = Math.Clamp(MathF.Round((Decibels(mouse.Y) + _eqDragOffset) * 10) / 10, -Tone.MaxGain, Tone.MaxGain);
            var tone = curves[dragged].Tone.With(_eqDragBand, wanted);
            if (tone != curves[dragged].Tone) change = (_eqDragRow, tone);
        }
        else if (hovered && ImGui.IsMouseDoubleClicked(0))
        {
            // A dot is where a band is centered, on the selected curve.
            var selected = curves.FindIndex(curve => curve.Row == _eqRow && curve.Editable);
            for (var band = 0; selected >= 0 && band < Tone.Bands; band++)
            {
                var centre = new Vector2(X(Equalizer.Frequencies[band]), Y(Equalizer.ResponseDb(curves[selected].Tone, Equalizer.Frequencies[band])));
                if (Vector2.DistanceSquared(mouse, centre) < 18 * 18)
                    change = (curves[selected].Row, curves[selected].Tone.With(band, 0));
            }
        }

        draw.AddRectFilled(origin, origin + new Vector2(width, Height), Colour(0.11f), 4f);
        foreach (var decibels in (float[])[-12, -6, 0, 6, 12])
        {
            draw.AddLine(new Vector2(origin.X, Y(decibels)), new Vector2(origin.X + width, Y(decibels)),
                Colour(decibels == 0 ? 0.45f : 0.2f));
            var label = $"{decibels:+0;-0;0} dB";
            var at = new Vector2(origin.X + 4, Y(decibels) - ImGui.GetTextLineHeight() / 2);
            draw.AddRectFilled(at - new Vector2(2, 0), at + ImGui.CalcTextSize(label) + new Vector2(2, 0), Colour(0.11f));
            draw.AddText(at, Colour(0.6f), label);
        }
        foreach (var (hertz, label) in ((float, string)[])[(100, "100 Hz"), (1000, "1 kHz"), (10_000, "10 kHz")])
        {
            draw.AddLine(new Vector2(X(hertz), origin.Y), new Vector2(X(hertz), origin.Y + Height), Colour(0.2f));
            draw.AddText(new Vector2(X(hertz) + 4, origin.Y + Height - 18), Colour(0.6f), label);
        }

        // The curve being edited is on top of the others. A dragged curve, or one the pointer is on, is thicker.
        var order = Enumerable.Range(0, curves.Count).OrderBy(i => curves[i].Row == _eqRow).ToArray();
        foreach (var i in order)
        {
            var curve = curves[i];
            var line = ImGui.GetColorU32(curve.Colour);
            var tone = change is { } edited && edited.Row == curve.Row ? edited.Tone : curve.Tone;
            var thick = curve.Row == _eqRow ? 2.5f : 1.5f;
            if (curve.Row == _eqDragRow || (_eqDragRow < 0 && i == pointed)) thick += 1.5f;
            for (var x = 0; x <= (int)width; x += 2)
                draw.PathLineTo(new Vector2(origin.X + x, Y(Equalizer.ResponseDb(tone, 20 * MathF.Pow(1000, x / width)))));
            draw.PathStroke(line, ImDrawFlags.None, thick);
            if (curve.Row != _eqRow) continue;
            for (var band = 0; band < Tone.Bands; band++)
            {
                var centre = new Vector2(X(Equalizer.Frequencies[band]), Y(Equalizer.ResponseDb(tone, Equalizer.Frequencies[band])));
                draw.AddCircleFilled(centre, 5, line);
                draw.AddCircle(centre, 5, Colour(0.05f), 0, 1.5f);
            }
        }

        // A name for each curve, in its color, at the top right.
        var labelY = origin.Y + 4;
        foreach (var curve in curves)
        {
            draw.AddText(new Vector2(origin.X + width - ImGui.CalcTextSize(curve.Name).X - 8, labelY),
                ImGui.GetColorU32(curve.Colour), curve.Name);
            labelY += ImGui.GetTextLineHeight();
        }
        draw.AddRect(origin, origin + new Vector2(width, Height), ImGui.GetColorU32(ImGuiCol.Border), 4f, ImDrawFlags.None, 1f);
        return change;
    }

    private readonly float[] _live = new float[4096];

    // The sound that has just been played, drawn as it goes by.
    private void LiveWaveform(PlayerStatus status)
    {
        const float Height = 110;
        var width = ImGui.GetContentRegionAvail().X;
        var origin = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        _model.Player.CopyRecent(_live);
        ImGui.Dummy(new Vector2(width, Height));
        Tip("The sound as it plays right now, a few thousandths of a second at a time.");
        draw.AddRectFilled(origin, origin + new Vector2(width, Height), Colour(0.11f), 4f);
        var middle = origin.Y + Height / 2;
        draw.AddLine(new Vector2(origin.X, middle), new Vector2(origin.X + width, middle), Colour(0.25f));

        var colour = Colour(status.Playing ? 0.95f : 0.5f);
        var columns = Math.Max(1, (int)width);
        for (var x = 0; x < columns; x++)
        {
            int from = x * _live.Length / columns, to = Math.Max(from + 1, (x + 1) * _live.Length / columns);
            float low = 0, high = 0;
            for (var i = from; i < to; i++)
            {
                low = Math.Min(low, _live[i]);
                high = Math.Max(high, _live[i]);
            }
            var half = Height / 2 - 3;
            draw.AddLine(new Vector2(origin.X + x, middle - Math.Clamp(high, -1, 1) * half),
                new Vector2(origin.X + x, middle - Math.Clamp(low, -1, 1) * half + 1), colour);
        }
        draw.AddRect(origin, origin + new Vector2(width, Height), ImGui.GetColorU32(ImGuiCol.Border), 4f, ImDrawFlags.None, 1f);
    }

    // The whole song, built while it plays, with a window marking where the live waveform above is.
    private void SongWaveform(PlayerStatus status)
    {
        const float Height = 110;
        var wave = _model.SongWaveform(status.Playing);
        var width = ImGui.GetContentRegionAvail().X;
        var origin = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        ImGui.Dummy(new Vector2(width, Height));
        Tip("The loudness of the intro and the loop, drawn when the song plays and again when it changes. The box is where the live waveform is.");
        draw.AddRectFilled(origin, origin + new Vector2(width, Height), Colour(0.11f), 4f);
        if (wave is null)
        {
            var text = "Play the song to draw it";
            draw.AddText(origin + new Vector2((width - ImGui.CalcTextSize(text).X) / 2, Height / 2 - ImGui.GetTextLineHeight() / 2),
                Colour(0.5f), text);
            draw.AddRect(origin, origin + new Vector2(width, Height), ImGui.GetColorU32(ImGuiCol.Border), 4f, ImDrawFlags.None, 1f);
            return;
        }

        var colour = ImGui.GetColorU32(Colour(status.Playing ? 0.8f : 0.5f));
        for (var x = 0; x < (int)width; x++)
        {
            var peak = wave.Peaks[(int)(x / width * wave.Peaks.Length)] * (Height / 2 - 3);
            draw.AddLine(origin + new Vector2(x, Height / 2 - peak), origin + new Vector2(x, Height / 2 + peak + 1), colour);
        }

        var loop = width * wave.LoopStart;
        draw.AddLine(origin + new Vector2(loop, 0), origin + new Vector2(loop, Height), Colour(0.45f));
        draw.AddText(origin + new Vector2(loop + 4, 2), Colour(0.6f), "Loop starts");
        if (_model.WaveformIsStale)
            draw.AddText(origin + new Vector2(width - ImGui.CalcTextSize("Updating").X - 8, 2), Colour(0.6f), "Updating");

        if (status.Playing && status.Section is not (SectionKind.Outro or SectionKind.Break))
        {
            var song = _model.Arranged.Song;
            var before = status.Section == SectionKind.Intro ? 0 : song.Intro.LengthTicks + song.LoopOffset(status.LoopStep);
            var total = song.Intro.LengthTicks + song.LoopLengthTicks;
            var at = width * (float)((before + status.Position) / total);
            // The live view holds the last few thousandths of a second, which end where the song is now.
            var seconds = _live.Length / 48000f;
            var span = wave.Frames > 0 ? width * seconds * 48000f / wave.Frames : 0;
            var left = Math.Clamp(at - Math.Max(span, 8), 0, width - 8);
            var right = Math.Min(width, left + Math.Max(span, 8));
            draw.AddRect(origin + new Vector2(left, 1), origin + new Vector2(right, Height - 1),
                ImGui.GetColorU32(new Vector4(1, 1, 1, 1)), 0f, ImDrawFlags.None, 2f);
        }

        draw.AddRect(origin, origin + new Vector2(width, Height), ImGui.GetColorU32(ImGuiCol.Border), 4f, ImDrawFlags.None, 1f);
    }
}

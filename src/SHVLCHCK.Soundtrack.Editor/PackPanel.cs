// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Editor.Ui;
using SHVLCHCK.Soundtrack.Core;
using SHVLCHCK.Soundtrack.Export;
using SHVLCHCK.Soundtrack.Runtime;

namespace SHVLCHCK.Soundtrack.Editor;

// The panel that opens when a game pack is exported, to choose which components go in it.
internal sealed partial class EditorGame
{
    private const string PackPanelName = "Export game pack";

    private bool _openPack;
    private PackSizes? _packSizes;

    // Every stinger, in the order the stinger buttons draw them. Built on first use, as the later ones are in another file.
    private static (StingerKind Kind, string Label)[]? _packStingers;
    private static (StingerKind Kind, string Label)[] PackStingers => _packStingers ??=
    [
        (StingerKind.Victory, "Victory"),
        (StingerKind.LevelUp, "Level up"),
        (StingerKind.GameOver, "Game over"),
        .. MoreStingers.Select(s => (s.Kind, s.Label)),
    ];

    // A bar under the button of the export that is running, filled as it goes, with what it is doing.
    // With no kind it shows whatever export is running, as on the tabs that have no export buttons.
    private void JobBar(JobKind? kind = null)
    {
        if (_model.Progress is not { } job || kind is not null && job.Kind != kind) return;
        var width = Gui.GetContentRegionAvail().X;
        var text = $"{(int)(job.Fraction * 100)}%  {job.Status}";
        // Cut to fit, from the right.
        while (text.Length > 4 && Gui.CalcTextSize(text).X > width - 16) text = text[..^4] + "...";
        Gui.BeginDisabled(false);
        ProgressButton(text, "jobbar", new Vector2(width, 0), (float)job.Fraction);
        Gui.EndDisabled();
    }

    private void PackPanel()
    {
        if (_openPack)
        {
            _openPack = false;
            _packSizes = _model.EstimatePack();
            Gui.OpenPopup(PackPanelName);
        }
        if (!BeginPanel(PackPanelName)) return;

        var states = _model.States;
        var sizes = _packSizes ??= _model.EstimatePack();
        var contents = _model.PackContents;
        var chosen = contents;

        // Small boxes with room around each.
        var padding = Gui.GetStyle().FramePadding;
        var spacing = Gui.GetStyle().ItemSpacing;
        Gui.PushTextWrapPos(Gui.GetFontSize() * 40);
        Gui.TextUnformatted("Choose what goes in the game pack. A game that needs only a main theme can leave the rest out, " +
            "and the pack is much smaller. A component that is left out is still listed in manifest.json, " +
            $"as {PackManifest.NotIncluded}.");
        Gui.PopTextWrapPos();
        Gui.Spacing();

        if (Gui.Button("Include all components", new Vector2(Gui.GetFontSize() * 13, 0))) chosen = PackContents.All;
        Tip("Put everything in the pack: every state, part and stinger, the outro, the break and the MIDI file.");
        Gui.SameLine();
        if (Gui.Button("Include nothing", new Vector2(Gui.GetFontSize() * 9, 0)))
            chosen = new PackContents
            {
                ExcludedStates = states.Select(s => s.Name).ToHashSet(),
                ExcludedStems = Enum.GetValues<Role>().ToHashSet(),
                ExcludedStingers = Enum.GetValues<StingerKind>().ToHashSet(),
                Outro = false, Break = false, Midi = false,
            };
        Tip("Clear every choice, then tick only what the game needs.");

        Gui.PushStyleVar(GuiStyleVar.FramePadding, new Vector2(padding.X, 1));
        Gui.PushStyleVar(GuiStyleVar.ItemSpacing, new Vector2(spacing.X, Gui.GetFontSize() * 0.6f));
        Gui.SeparatorText("Music: one mix for each game state");
        if (Gui.BeginTable("pack-states", 4, GuiTableFlags.SizingStretchSame))
        {
            foreach (var state in states)
            {
                Gui.TableNextColumn();
                var on = chosen.Includes(state);
                if (Gui.Checkbox(state.Name + "##state", ref on))
                    chosen = chosen with { ExcludedStates = Toggle(chosen.ExcludedStates, state.Name, on) };
                Tip($"A mix of the whole song, set up as the {state.Name} state, with its intro and loop: about {Size(sizes.Loop)}. " +
                    "For a game that plays mixes itself. The stems below can make every state on their own.");
            }
            Gui.EndTable();
        }

        Gui.SeparatorText("Music: one stem for each part");
        if (Gui.BeginTable("pack-stems", 4, GuiTableFlags.SizingStretchSame))
        {
            foreach (var role in Enum.GetValues<Role>())
            {
                Gui.TableNextColumn();
                var on = chosen.Includes(role);
                if (Gui.Checkbox(role.Label() + "##stem", ref on))
                    chosen = chosen with { ExcludedStems = Toggle(chosen.ExcludedStems, role, on) };
                Tip($"The {role.Label().ToLowerInvariant()} part alone, with its intro and loop: about {Size(sizes.Loop)}. " +
                    "The game fades the stems in and out to make each state, so a pack with no stems cannot be played by the game library.");
            }
            Gui.EndTable();
        }

        Gui.SeparatorText("Stingers: short sounds for events");
        if (Gui.BeginTable("pack-stingers", 4, GuiTableFlags.SizingStretchSame))
        {
            foreach (var (kind, label) in PackStingers)
            {
                Gui.TableNextColumn();
                var on = chosen.Includes(kind);
                if (Gui.Checkbox(label + "##stinger", ref on))
                    chosen = chosen with { ExcludedStingers = Toggle(chosen.ExcludedStingers, kind, on) };
                Tip($"Every version of the {label.ToLowerInvariant()} stinger: about {Size(sizes.Stingers[kind])}.");
            }
            Gui.EndTable();
        }

        Gui.SeparatorText("Also");
        if (Gui.BeginTable("pack-other", 4, GuiTableFlags.SizingStretchSame))
        {
            Gui.TableNextColumn();
            var outro = chosen.Outro;
            if (Gui.Checkbox("Outro##pack", ref outro)) chosen = chosen with { Outro = outro };
            Tip($"The ending, to play when the music should finish: about {Size(sizes.Outro)}.");
            Gui.TableNextColumn();
            var rest = chosen.Break;
            if (Gui.Checkbox("Break##pack", ref rest)) chosen = chosen with { Break = rest };
            Tip($"The quiet four bar break: about {Size(sizes.Break)}.");
            Gui.TableNextColumn();
            var midi = chosen.Midi;
            if (Gui.Checkbox("MIDI file##pack", ref midi)) chosen = chosen with { Midi = midi };
            Tip("The song as a MIDI file, for a DAW. It is tiny.");
            Gui.TableNextColumn();
            var setup = chosen.SetupFile;
            if (Gui.Checkbox("C# file##pack", ref setup)) chosen = chosen with { SetupFile = setup };
            Tip("SoundtrackSetup.cs, a ready-made class that plays the pack in a MonoGame game. It is tiny, and needs at least one part (stem). Without it you write a few lines with StemPlayer yourself.");
            Gui.EndTable();
        }
        Gui.PopStyleVar(2);

        _model.PackContents = chosen;
        var empty = chosen.IsEmpty(states);
        Gui.Spacing();
        Gui.Text(empty
            ? "Nothing is chosen."
            : $"The pack will be about {Size(sizes.Total(chosen, states))}{(_model.Format == AudioFormat.Wav ? "" : " (an estimate for Ogg)")}.");
        Gui.Spacing();

        Gui.BeginDisabled(empty || _model.Job is not null);
        if (Gui.Button("Export", new Vector2(Gui.GetFontSize() * 9, 0)))
        {
            _model.ExportPack();
            Gui.CloseCurrentPopup();
        }
        Gui.EndDisabled();
        Tip(empty ? "Choose at least one component." : "Write the game pack with these components.");
        Gui.SameLine();
        if (Gui.Button("Cancel", new Vector2(Gui.GetFontSize() * 9, 0))) Gui.CloseCurrentPopup();
        Tip("Close this without exporting. The choices are kept for next time.");
        Gui.EndPopup();
    }

    // The set of left-out items, with one item put back or taken out.
    private static IReadOnlySet<T> Toggle<T>(IReadOnlySet<T> excluded, T item, bool included)
    {
        var next = excluded.ToHashSet();
        if (included) next.Remove(item);
        else next.Add(item);
        return next;
    }

    private static string Size(long bytes) => bytes switch
    {
        >= 10_000_000 => $"{bytes / 1_000_000} MB",
        >= 1_000_000 => $"{bytes / 1_000_000.0:0.0} MB",
        _ => $"{Math.Max(1, bytes / 1000)} KB",
    };
}

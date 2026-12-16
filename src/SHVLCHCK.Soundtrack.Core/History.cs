// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>Undo and redo over immutable snapshots.</summary>
public sealed class History<T>(T initial)
{
    private readonly List<(T State, string Label)> _past = [];
    private readonly List<(T State, string Label)> _future = [];
    private string _label = "";

    /// <summary>The current state.</summary>
    public T Present { get; private set; } = initial;

    /// <summary>What an undo would revert, or null when there is nothing to undo.</summary>
    public string? UndoLabel => _past.Count > 0 ? _label : null;

    /// <summary>What a redo would reapply, or null when there is nothing to redo.</summary>
    public string? RedoLabel => _future.Count > 0 ? _future[^1].Label : null;

    /// <summary>Makes a new state current, keeping the old one for undo.</summary>
    /// <param name="next">The new state.</param>
    /// <param name="label">What changed, for menus.</param>
    /// <param name="merge">
    /// Folds this change into the previous one with the same label, so dragging a slider is one step.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is null.</exception>
    public void Apply(T next, string label, bool merge = false)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (EqualityComparer<T>.Default.Equals(next, Present)) return;
        if (!merge || label != _label || _past.Count == 0 || _future.Count > 0) _past.Add((Present, _label));
        _future.Clear();
        (Present, _label) = (next, label);
    }

    /// <summary>Goes back one step.</summary>
    /// <returns>True if there was a step to go back.</returns>
    public bool Undo() => Step(_past, _future);

    /// <summary>Goes forward one step.</summary>
    /// <returns>True if there was a step to go forward.</returns>
    public bool Redo() => Step(_future, _past);

    private bool Step(List<(T State, string Label)> from, List<(T State, string Label)> to)
    {
        if (from.Count == 0) return false;
        to.Add((Present, _label));
        (Present, _label) = from[^1];
        from.RemoveAt(from.Count - 1);
        return true;
    }

    /// <summary>Starts over, for a newly opened project.</summary>
    public void Reset(T state)
    {
        _past.Clear();
        _future.Clear();
        (Present, _label) = (state, "");
    }
}

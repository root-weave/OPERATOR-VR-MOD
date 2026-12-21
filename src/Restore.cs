using System;
using System.Collections.Generic;

namespace OperatorVR;

/// <summary>
/// Restore contract as a primitive (PRINCIPLES 16): register how to put something back,
/// then <see cref="Release"/> everything at once. Used for every takeover - renderers,
/// canvases, layers, parents, scales - so a restore can't be forgotten or drift.
/// </summary>
internal sealed class Restore
{
    private readonly List<Action> _undo = new();

    internal int Count => _undo.Count;

    /// <summary>Registers one undo action (run last-registered-first on Release).</summary>
    internal void Add(Action undo)
    {
        if (undo != null)
            _undo.Add(undo);
    }

    internal void Release()
    {
        for (var i = _undo.Count - 1; i >= 0; i--)
            try { _undo[i](); } catch { }
        _undo.Clear();
    }
}

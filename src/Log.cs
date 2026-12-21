using System;
using System.Collections.Generic;

namespace OperatorVR;

/// <summary>
/// Logging as a primitive (PRINCIPLES 16): one line per event at most, or at most one every
/// N seconds per id - replacing the dozens of hand-rolled `_logs++ &lt; N` counters.
/// </summary>
internal static class Log
{
    private static readonly HashSet<string> s_once = new();
    private static readonly Dictionary<string, float> s_last = new();

    /// <summary>Logs the message only the first time this id is seen.</summary>
    internal static void Once(string id, string message)
    {
        if (s_once.Add(id))
            Plugin.Logger.LogInfo(message);
    }

    /// <summary>Logs at most one message per id every <paramref name="seconds"/>.</summary>
    internal static void Rate(string id, float seconds, string message)
    {
        var now = UnityEngine.Time.unscaledTime;
        if (s_last.TryGetValue(id, out var last) && now - last < seconds)
            return;
        s_last[id] = now;
        Plugin.Logger.LogInfo(message);
    }

    /// <summary>Forgets all state (a new scene starts fresh).</summary>
    internal static void Reset()
    {
        s_once.Clear();
        s_last.Clear();
    }
}

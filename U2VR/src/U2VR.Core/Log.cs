using System;
using System.Collections.Generic;

namespace U2VR.Core;

/// <summary>
/// Logging as a primitive (PRINCIPLES 16): one line per event at most, or at most one every
/// N seconds per id - replacing the dozens of hand-rolled `_logs++ &lt; N` counters.
/// The host (the loader or a game adapter) installs the writers; Core never depends on one.
/// </summary>
public static class Log
{
    /// <summary>Where Info lines go. The host installs it (e.g. BepInEx's log source).</summary>
    public static Action<string> InfoWriter = _ => { };
    public static Action<string> WarnWriter = _ => { };
    public static Action<string> ErrorWriter = _ => { };

    private static readonly HashSet<string> s_once = new();
    private static readonly Dictionary<string, float> s_last = new();

    public static void Info(string message) => InfoWriter(message);
    public static void Warn(string message) => WarnWriter(message);
    public static void Error(string message) => ErrorWriter(message);

    /// <summary>Logs the message only the first time this id is seen.</summary>
    public static void Once(string id, string message)
    {
        if (s_once.Add(id))
            InfoWriter(message);
    }

    /// <summary>Logs at most one message per id every <paramref name="seconds"/>.</summary>
    public static void Rate(string id, float seconds, string message)
    {
        var now = UnityEngine.Time.unscaledTime;
        if (s_last.TryGetValue(id, out var last) && now - last < seconds)
            return;
        s_last[id] = now;
        InfoWriter(message);
    }

    /// <summary>Forgets all state (a new scene starts fresh).</summary>
    public static void Reset()
    {
        s_once.Clear();
        s_last.Clear();
    }
}

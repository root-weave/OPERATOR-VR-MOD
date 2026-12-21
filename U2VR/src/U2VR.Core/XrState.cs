namespace U2VR.Core;

/// <summary>
/// Whether the XR display is running and frames go to the headset. The session owner (the bootstrap)
/// keeps it up to date; other systems read it instead of reaching into the bootstrap.
/// </summary>
public static class XrState
{
    public static bool IsRunning { get; set; }
}

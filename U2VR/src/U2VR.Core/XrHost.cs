using System;

namespace U2VR.Core;

/// <summary>
/// Everything the XR session and the head pose need to know about the game they run in.
/// The adapter implements this; Core never names a game type. Values are read live, so a
/// config entry edited at runtime takes effect the same way it did in the original mod.
/// </summary>
public interface IXrHost
{
    // ---- Session ----
    /// <summary>Scenes where VR should wait (loading screen, main menu).</summary>
    string[] FrontEndScenes { get; }
    bool AutoStart { get; }
    float AutoStartDelay { get; }
    bool PauseInMainMenu { get; }
    OpenXRNative.RenderMode RenderMode { get; }
    OpenXRNative.DepthSubmissionMode DepthSubmission { get; }
    float RenderScale { get; }
    string Runtime { get; }
    string ActionSetName { get; }
    string ActionSetLocalizedName { get; }

    // ---- Head pose ----
    bool PositionalTracking { get; }
    bool UseGamePitch { get; }
    bool FixUpsideDown { get; }
    string RecenterKey { get; }
    bool RecenterOnLoad { get; }
    bool LockEyeWhenAiming { get; }
    bool TouchControls { get; }
    bool SteadyEyeHeight { get; }
    bool Diagnostics { get; }

    /// <summary>The game's local player root, or null until it is found. The adapter owns the lookup and its cache.</summary>
    UnityEngine.Transform PlayerRoot { get; }
    bool IsAimingDownSights { get; }
    UnityEngine.Transform ActiveWeaponParent { get; }
    UnityEngine.Transform ActiveWeapon { get; }

    /// <summary>Ask the head system to recenter a moment from now (any thread).</summary>
    void RecenterAfter(int milliseconds, string why);
}

/// <summary>What a host gets when no adapter has installed itself: stereo and head tracking only.</summary>
public sealed class DefaultXrHost : IXrHost
{
    public string[] FrontEndScenes { get; set; } = Array.Empty<string>();
    public bool AutoStart { get; set; }
    public float AutoStartDelay { get; set; } = 30f;
    public bool PauseInMainMenu { get; set; } = true;
    public OpenXRNative.RenderMode RenderMode { get; set; } = OpenXRNative.RenderMode.MultiPass;
    public OpenXRNative.DepthSubmissionMode DepthSubmission { get; set; } = OpenXRNative.DepthSubmissionMode.None;
    public float RenderScale { get; set; } = 0.8f;
    public string Runtime { get; set; } = "";
    public string ActionSetName { get; set; } = "u2vr";
    public string ActionSetLocalizedName { get; set; } = "U2VR";

    public bool PositionalTracking { get; set; } = true;
    public bool UseGamePitch { get; set; }
    public bool FixUpsideDown { get; set; } = true;
    public string RecenterKey { get; set; } = "";
    public bool RecenterOnLoad { get; set; } = true;
    public bool LockEyeWhenAiming { get; set; }
    public bool TouchControls { get; set; }
    public bool SteadyEyeHeight { get; set; } = true;
    public bool Diagnostics { get; set; }

    public UnityEngine.Transform PlayerRoot { get; set; }
    public bool IsAimingDownSights { get; set; }
    public UnityEngine.Transform ActiveWeaponParent { get; set; }
    public UnityEngine.Transform ActiveWeapon { get; set; }

    public void RecenterAfter(int milliseconds, string why) { }
}

/// <summary>The installed host. The adapter sets <see cref="Current"/> while loading.</summary>
public static class XrHost
{
    public static IXrHost Current { get; set; } = new DefaultXrHost();
}

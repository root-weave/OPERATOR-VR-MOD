using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace U2VR.Core;

/// <summary>
/// Registers the controllers with UnityOpenXR, the way the package's OpenXRInput.AttachActionSets does for an
/// interaction profile (com.unity.xr.openxr 1.19, Runtime/input/OpenXRInput.cs). Without this the runtime has no
/// actions, so no controllers appear. Must run after xrBeginSession and before the input subsystem starts, once
/// per session. Afterwards the controllers are ordinary XR InputDevices with the usages named below.
///
/// Two interaction profiles are offered: Oculus Touch (the original mod hardware) and Valve Frame (Steam Frame
/// controllers). The runtime activates the one its hardware supports; the other registration is inert. The Frame
/// paths come from https://partner.steamgames.com/doc/steamhardware/steamframe/input.
/// </summary>
public static class OpenXRInputSetup
{
    private const string Lib = "UnityOpenXR";

    private const string TouchProfile = "/interaction_profiles/oculus/touch_controller";
    private const string FrameProfile = "/interaction_profiles/valve/frame_controller_valve";

    private const string Left = "/user/hand/left";
    private const string Right = "/user/hand/right";

    // InputDeviceCharacteristics: HeldInHand 4 | TrackedDevice 32 | Controller 64 | Left 256 / Right 512
    private const uint LeftHand = 4 | 32 | 64 | 256;
    private const uint RightHand = 4 | 32 | 64 | 512;

    // OpenXRInteractionFeature.ActionType
    private const uint Binary = 0, Axis1D = 1, Axis2D = 2, Pose = 3, Vibrate = 4;

    [StructLayout(LayoutKind.Explicit)]
    private struct SerializedGuid
    {
        [FieldOffset(0)] public ulong ulong1;
        [FieldOffset(8)] public ulong ulong2;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct SerializedBinding
    {
        public ulong actionId;
        public string path;
    }

    [DllImport(Lib, EntryPoint = "OpenXRInputProvider_RegisterDeviceDefinition", CharSet = CharSet.Ansi)]
    private static extern ulong RegisterDeviceDefinition(string userPath, string interactionProfile, [MarshalAs(UnmanagedType.I1)] bool isAdditive,
                                                         uint characteristics, string name, string manufacturer, string serialNumber);

    [DllImport(Lib, EntryPoint = "OpenXRInputProvider_CreateActionSet", CharSet = CharSet.Ansi)]
    private static extern ulong CreateActionSet(string name, string localizedName, SerializedGuid guid);

    [DllImport(Lib, EntryPoint = "OpenXRInputProvider_CreateAction", CharSet = CharSet.Ansi)]
    private static extern ulong CreateAction(ulong actionSetId, string name, string localizedName, uint actionType, SerializedGuid guid,
                                             string[] userPaths, uint userPathCount, [MarshalAs(UnmanagedType.I1)] bool isAdditive,
                                             string[] usages, uint usageCount);

    [DllImport(Lib, EntryPoint = "OpenXRInputProvider_SuggestBindings", CharSet = CharSet.Ansi)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool SuggestBindings(string interactionProfile, SerializedBinding[] bindings, uint count);

    [DllImport(Lib, EntryPoint = "OpenXRInputProvider_AttachActionSets")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool AttachActionSets();

    /// <summary>A binding path per hand, relative to /user/hand/left or /user/hand/right (null = none).</summary>
    private readonly struct Paths
    {
        public readonly string Left, Right;
        public Paths(string left, string right) { Left = left; Right = right; }
    }

    // name, type, usage (the XR InputDevice feature name), Touch paths, Frame paths.
    // OpenXR action names must be lowercase path-safe (the package lowercases them).
    private static readonly (string name, uint type, string usage, Paths touch, Paths frame)[] Actions =
    {
        ("devicepose", Pose, "Device", new( "/input/grip/pose", "/input/grip/pose"), new("/input/grip/pose", "/input/grip/pose")),
        ("pointer", Pose, "Pointer", new("/input/aim/pose", "/input/aim/pose"), new("/input/aim/pose", "/input/aim/pose")),
        ("trigger", Axis1D, "Trigger", new("/input/trigger/value", "/input/trigger/value"), new("/input/trigger/value", "/input/trigger/value")),
        ("triggerpressed", Binary, "TriggerButton", new("/input/trigger/value", "/input/trigger/value"), new("/input/trigger/click", "/input/trigger/click")),
        ("grip", Axis1D, "Grip", new("/input/squeeze/value", "/input/squeeze/value"), new("/input/squeeze/value", "/input/squeeze/value")),
        ("grippressed", Binary, "GripButton", new("/input/squeeze/value", "/input/squeeze/value"), new("/input/squeeze/click", "/input/squeeze/click")),
        ("thumbstick", Axis2D, "Primary2DAxis", new("/input/thumbstick", "/input/thumbstick"), new("/input/thumbstick", "/input/thumbstick")),
        ("thumbstickclicked", Binary, "Primary2DAxisClick", new("/input/thumbstick/click", "/input/thumbstick/click"), new("/input/thumbstick/click", "/input/thumbstick/click")),
        // Thumb resting on the thumbrest: on Frame the thumbstick's own touch signal is the only one offered
        ("thumbresttouched", Binary, "ThumbrestTouch", new("/input/thumbrest/touch", "/input/thumbrest/touch"), new("/input/thumbstick/touch", "/input/thumbstick/touch")),
        // X / A and Y / B on Touch; Frame has all four face buttons on the right hand
        ("primarybutton", Binary, "PrimaryButton", new("/input/x/click", "/input/a/click"), new(null, "/input/a/click")),
        ("secondarybutton", Binary, "SecondaryButton", new("/input/y/click", "/input/b/click"), new(null, "/input/b/click")),
        ("xbutton", Binary, "XButton", new(null, null), new(null, "/input/x/click")),
        ("ybutton", Binary, "YButton", new(null, null), new(null, "/input/y/click")),
        // Only the left Touch controller has an app menu button; Frame has it on the right
        ("menu", Binary, "MenuButton", new("/input/menu/click", null), new(null, "/input/menu/click")),
        ("view", Binary, "ViewButton", new(null, null), new("/input/view/click", null)),
        ("leftbumper", Binary, "LeftBumper", new(null, null), new("/input/bumper/click", null)),
        ("rightbumper", Binary, "RightBumper", new(null, null), new(null, "/input/bumper/click")),
        // Frame's one D-pad, on the left hand
        ("dpadup", Binary, "DpadUp", new(null, null), new("/input/dpad_up/click", null)),
        ("dpaddown", Binary, "DpadDown", new(null, null), new("/input/dpad_down/click", null)),
        ("dpadleft", Binary, "DpadLeft", new(null, null), new("/input/dpad_left/click", null)),
        ("dpadright", Binary, "DpadRight", new(null, null), new("/input/dpad_right/click", null)),
        // Vibration: without an output action the controllers reported no haptics
        ("haptic", Vibrate, "Haptic", new("/output/haptic", "/output/haptic"), new("/output/haptic", "/output/haptic")),
    };

    /// <summary>Returns true if the action sets were attached; logs what failed otherwise.
    /// <paramref name="actionSetName"/> must be lowercase and path-safe.</summary>
    public static bool Attach(string actionSetName, string localizedName = null)
    {
        try
        {
            var set = CreateActionSet(actionSetName, localizedName ?? actionSetName, new SerializedGuid());
            if (set == 0)
            {
                Log.Warn("[Controllers] Creating the action set failed");
                return false;
            }

            var ids = new ulong[Actions.Length];
            for (var i = 0; i < Actions.Length; i++)
            {
                var (name, type, usage, touch, frame) = Actions[i];
                var hands = new List<string>();
                if (touch.Left != null || frame.Left != null) hands.Add(Left);
                if (touch.Right != null || frame.Right != null) hands.Add(Right);
                ids[i] = CreateAction(set, name, name, type, new SerializedGuid(), hands.ToArray(), (uint)hands.Count, false, new[] { usage }, 1);
                if (ids[i] == 0)
                {
                    Log.Warn($"[Controllers] Creating action '{name}' failed");
                    return false;
                }
            }

            var touchOk = Suggest(TouchProfile, "Oculus Touch Controller OpenXR", "Oculus", ids, false, false);
            var frameOk = Suggest(FrameProfile, "Steam Frame Controller OpenXR", "Valve", ids, true, false);
            if (!frameOk)
                frameOk = Suggest(FrameProfile, "Steam Frame Controller OpenXR", "Valve", ids, true, true);
            if (!touchOk && !frameOk)
            {
                Log.Warn("[Controllers] No interaction profile accepted the bindings");
                return false;
            }

            if (!AttachActionSets())
            {
                Log.Warn("[Controllers] Attaching the action sets failed");
                return false;
            }
            Log.Info($"[Controllers] Actions attached ({Actions.Length} actions; Touch profile {(touchOk ? "bound" : "not bound")}, " +
                     $"Frame profile {(frameOk ? "bound" : "not bound")})");
            return true;
        }
        catch (Exception e)
        {
            Log.Warn($"[Controllers] Input setup failed: {e.GetType().Name}: {e.Message}");
            return false;
        }
    }

    /// <summary>Registers one interaction profile's devices and suggests its bindings.</summary>
    private static bool Suggest(string profile, string deviceName, string manufacturer, ulong[] ids, bool frame, bool shoulder)
    {
        if (RegisterDeviceDefinition(Left, profile, false, LeftHand, deviceName, manufacturer, "") == 0 ||
            RegisterDeviceDefinition(Right, profile, false, RightHand, deviceName, manufacturer, "") == 0)
        {
            Log.Warn($"[Controllers] Registering the controller devices for '{profile}' failed");
            return false;
        }

        var bindings = new List<SerializedBinding>();
        for (var i = 0; i < Actions.Length; i++)
        {
            var paths = frame ? Actions[i].frame : Actions[i].touch;
            Add(bindings, ids[i], Left, paths.Left, shoulder);
            Add(bindings, ids[i], Right, paths.Right, shoulder);
        }
        if (!SuggestBindings(profile, bindings.ToArray(), (uint)bindings.Count))
        {
            Log.Warn($"[Controllers] Suggesting bindings for '{profile}' failed{(shoulder ? " (shoulder paths too)" : "")}");
            return false;
        }
        Log.Info($"[Controllers] '{profile}' bound ({bindings.Count} bindings{(shoulder ? ", /input/shoulder paths" : "")})");
        return true;
    }

    private static void Add(List<SerializedBinding> bindings, ulong id, string hand, string path, bool shoulder)
    {
        if (path == null)
            return;
        if (shoulder)
            path = path.Replace("/input/bumper/", "/input/shoulder/");
        bindings.Add(new SerializedBinding { actionId = id, path = hand + path });
    }
}

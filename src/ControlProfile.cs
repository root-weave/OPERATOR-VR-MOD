using System;
using System.Collections.Generic;

namespace OperatorVR;

/// <summary>
/// The control styles the mod can present. Legacy reproduces the upstream 1.3.0 control spec
/// (see systems/Controls-Parity.md) on top of the current pipeline; Refined is the newer style.
/// A profile only changes mapping defaults and semantics - the input path and the surgical
/// fixes (grip hysteresis, NVG aim lock, F8, hand-aim smoothing) stay shared.
/// </summary>
internal static class ControlProfile
{
    internal const string LegacyName = "Legacy";
    internal const string RefinedName = "Refined";

    // The agreed Steam Frame map (systems/Frame-Controls-Map.md §10):
    //   base: sights, chamber/mag-check, next weapon, grenades, NVG on View
    //   left bumper layer: the four weapon slots
    //   right bumper alt layer: lights/IR/inspect/zero/brightness/bipod/drop/ATAK/photo/helmet
    internal const string LegacyTouchMap =
        "RightTrigger=Shoot, LeftTrigger=Aim, A=Run, B=Crouch, X=Reload, Y=Firemode, LeftStickClick=Prone, " +
        "RightStickClick=Interact, DpadUp=SwitchBetweenSights, DpadLeft=NextWeapon, " +
        "DpadRight=SwitchGrenades, DpadDown=ChamberRound, LeftDpadUp=SwitchPrimary, " +
        "LeftDpadDown=SwitchSecondary, LeftDpadLeft=SwitchSecondPrimary, LeftDpadRight=SwitchSpecialPurpose, " +
        "Menu=Escape, View=ToggleNVGs";

    internal const string RefinedTouchMap = LegacyTouchMap;

    // Earlier built-in defaults: an untouched cfg holding one of these follows the active profile.
    private const string LegacyTouchMapOldName =
        "RightTrigger=Shoot, LeftTrigger=Aim, A=Run, B=Crouch, X=Reload, Y=Firemode, LeftStickClick=Prone, " +
        "RightStickClick=Interact, DpadUp=SwitchBetweenSights, DpadLeft=LasersToggle, " +
        "DpadRight=SwitchGrenades, DpadDown=Recenter, LeftDpadUp=ToggleNVGs, LeftDpadLeft=NextWeapon, " +
        "LeftDpadDown=OpenATAK, LeftDpadRight=SwitchGrenades, Menu=Escape";

    private const string LegacyTouchMapV2 =
        "RightTrigger=Shoot, LeftTrigger=Aim, A=Run, B=Crouch, X=Reload, Y=Firemode, LeftStickClick=Prone, " +
        "RightStickClick=Interact, DpadUp=SwitchBetweenSights, DpadLeft=IRLaserLightsToggle, " +
        "DpadRight=SwitchGrenades, DpadDown=Recenter, LeftDpadUp=ToggleNVGs, LeftDpadLeft=NextWeapon, " +
        "LeftDpadDown=OpenATAK, LeftDpadRight=SwitchGrenades, Menu=Escape";

    private const string RefinedTouchMapV2 =
        "RightTrigger=Shoot, LeftTrigger=Aim, A=Run, B=Crouch, X=Reload, Y=Firemode, LeftStickClick=Prone, " +
        "RightStickClick=Interact, DpadUp=SwitchBetweenSights, DpadLeft=IRLaserLightsToggle, " +
        "DpadRight=SwitchGrenades, DpadDown=ToggleNVGs, LeftDpadLeft=NextWeapon, " +
        "LeftDpadDown=OpenATAK, LeftDpadRight=HealthMenu, Menu=Escape";

    private static bool? s_runtimeOverride;

    internal static bool Legacy
    {
        get
        {
            if (s_runtimeOverride.HasValue)
                return s_runtimeOverride.Value;
            return string.Equals(Plugin.ControlProfileSetting.Value, LegacyName, StringComparison.OrdinalIgnoreCase);
        }
    }

    internal static string ProfileName => Legacy ? LegacyName : RefinedName;

    internal static string DefaultTouchMap => Legacy ? LegacyTouchMap : RefinedTouchMap;

    /// <summary>TouchMap in use: an edited map wins, an untouched built-in default follows the profile.</summary>
    internal static string TouchMap
    {
        get
        {
            var value = Plugin.TouchMap.Value ?? "";
            return IsBuiltIn(value) ? DefaultTouchMap : value;
        }
    }

    private static bool IsBuiltIn(string value)
    {
        var v = Normalize(value);
        foreach (var built in new[] { LegacyTouchMap, RefinedTouchMap, LegacyTouchMapOldName, LegacyTouchMapV2, RefinedTouchMapV2 })
            if (v == Normalize(built))
                return true;
        return false;
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";
        var parts = new List<string>();
        foreach (var part in value.Split(','))
        {
            var p = part.Trim();
            if (p.Length > 0)
                parts.Add(p);
        }
        return string.Join(", ", parts);
    }

    // Profile-resolved semantics. Legacy follows the 1.3.0 notes for interact/bench, but the
    // foregrip is a plain toggle in both profiles: the same button (left trigger) grips and
    // lets go, so neither hand distance nor resting position decides it (VR accessibility/rest).
    internal static bool FrontGripToggle => Plugin.FrontGripToggle.Value;
    internal static bool HoldToInteract => !Legacy && Plugin.HoldToInteract.Value;
    internal static string BenchRotateButton => Legacy ? "Game" : Plugin.BenchRotateButton.Value;

    /// <summary>Diagnostics-only F11 test toggle: switches profile in memory, leaving the config alone.</summary>
    internal static void CycleRuntime()
    {
        s_runtimeOverride = !Legacy;
        Plugin.Logger.LogWarning($"[Profile] Test override: {ProfileName} (F11, Diagnostics only; config unchanged)");
        LogSummary();
    }

    internal static void LogSummary()
    {
        Plugin.Logger.LogInfo($"[Profile] Controls: {ProfileName}" + (s_runtimeOverride.HasValue ? " (runtime override)" : "") +
                              (Legacy ? " - the upstream 1.3.0 touch spec, adapted to the current game" : " - the newer style"));
        var map = TouchMap;
        Plugin.Logger.LogInfo($"[Profile] TouchMap: {map}");
        if (map != (Plugin.TouchMap.Value ?? ""))
            Plugin.Logger.LogInfo("[Profile] TouchMap: the config still holds a built-in default, so the profile's map is used; edit TouchMap to override it");
        Plugin.Logger.LogInfo($"[Profile] Front grip: {(FrontGripToggle ? "toggle (stays until the trigger)" : "lets go when the hand moves away")}; " +
                              $"Interact: {(HoldToInteract ? "hold-to-interact" : "plain click")}; bench rotate: " +
                              (Legacy ? "the game's own drag plus the trigger swing (1.3.0)" : BenchRotateButton));
        Plugin.Logger.LogInfo("[Profile] Shared in both profiles: grip hysteresis + debounce, F8 force keyboard/mouse, NVG aim lock, hand-aim smoothing, recenter (right grip / stick combo)");
    }
}

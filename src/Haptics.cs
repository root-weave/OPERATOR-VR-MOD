using System;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.XR;

namespace OperatorVR;

/// <summary>
/// Controller vibration with the Touch controllers (Controls.Haptics):
///   - each shot: a kick in the right hand (and a lighter one in the left, Controls.HapticsBothHands). A shot is a round
///     leaving the gun in hand: its magazine plus chamber count going down with the same magazine in (a reload swaps
///     the magazine; chambering a round moves one from the magazine to the chamber and doesn't change the total)
///   - short buzzes as feedback (TouchKeys): the virtual stock on/off, a double tap recognised, Interact sent.
/// Added 2026-11-04: most of a day's confusion came from not knowing what state things were in.
/// </summary>
public class Haptics : MonoBehaviour
{
    public Haptics(IntPtr ptr) : base(ptr) { }

    private static bool s_logged, s_failedLogged;

    /// <summary>A vibration on one controller: strength 0..1, for this many seconds.</summary>
    internal static void Pulse(XRNode hand, float strength, float seconds)
    {
        if (!Plugin.Haptics.Value || !OpenXRBootstrap.IsRunning || !Plugin.TouchControls.Value)
            return;
        try
        {
            var d = InputDevices.GetDeviceAtXRNode(hand);
            if (!d.isValid)
                return;
            var ok = d.SendHapticImpulse(0u, Mathf.Clamp01(strength), Mathf.Max(0.005f, seconds));
            if (ok && !s_logged)
            {
                s_logged = true;
                Plugin.Logger.LogInfo($"[Haptics] Controller vibration works ({hand})");
            }
            else if (!ok && !s_failedLogged)
            {
                s_failedLogged = true;
                Plugin.Logger.LogWarning($"[Haptics] The {hand} controller didn't take a vibration (not supported by this runtime?)");
            }
        }
        catch (Exception e)
        {
            if (!s_failedLogged)
            {
                s_failedLogged = true;
                Plugin.Logger.LogWarning($"[Haptics] vibration failed: {e.GetType().Name}: {e.Message}");
            }
        }
    }

    // Shot detection: the gun in hand, its magazine, and rounds left (magazine + chamber) last frame
    private PlayerNetworking _me;
    private float _nextFind;
    private IntPtr _weapon, _mag;
    private int _rounds = -1;
    private int _shotLogs;

    // "IRLaserLight on" / "IRLaserLight off" in the radio voice (Controls.IRLaserLightVoice, 2026-11-04): the gun's IRLaserLight parts
    // (lightState 0 = off), found again when the gun in hand changes, checked every frame
    private IntPtr _IRLaserLightWeapon;
    private IRLaserLight[] _IRLaserLights = Array.Empty<IRLaserLight>();
    private int _IRLaserLightState = -1;
    private int _IRLaserLightLogs;

    // The gun's IRLaserLights aren't under it (GetComponentsInChildren found none, 2026-11-04: "No IRLaserLight on the gun in hand"
    // every time): the game lists them on the gun (Weapon.IRLaserLights, GameObjects) and each IRLaserLight script points back at
    // its gun (IRLaserLight.weapon). Both are looked at, again every 2 s (attachments come and go on the bench)
    private float _nextIRLaserLightScan;
    private int _IRLaserLightObjects;
    private bool _IRLaserLightListed;
    private Weapon _IRLaserLightGun;

    private void WatchIRLaserLight(Weapon weapon)
    {
        if (weapon.Pointer != _IRLaserLightWeapon || Time.unscaledTime >= _nextIRLaserLightScan)
        {
            var newGun = weapon.Pointer != _IRLaserLightWeapon;
            _IRLaserLightWeapon = weapon.Pointer;
            _IRLaserLightGun = weapon;
            _nextIRLaserLightScan = Time.unscaledTime + 2f;
            var list = new System.Collections.Generic.List<IRLaserLight>();
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<IRLaserLight>(), FindObjectsSortMode.None))
            {
                var l = o.TryCast<IRLaserLight>();
                                var lt = l.GetType();
                var lw = lt.GetProperty("weapon")?.GetValue(l) as Component;
                if (lw == null) lw = lt.GetField("weapon")?.GetValue(l) as Component;
                if (l != null && lw != null && lw.Pointer == weapon.Pointer)
                    list.Add(l);
            }
            _IRLaserLights = list.ToArray();
                        try
            {
                var listProp = weapon.GetType().GetProperty("IRLaserLights")?.GetValue(weapon);
                if (listProp == null) listProp = weapon.GetType().GetField("IRLaserLights")?.GetValue(weapon);
                var col = listProp as System.Collections.ICollection;
                _IRLaserLightObjects = col != null ? col.Count : 0;
            }
            catch { _IRLaserLightObjects = 0; }
            if (newGun)
            {
                _IRLaserLightState = -1;   // a new gun: learn its state without speaking
                _IRLaserLightListed = false;
            }
            if (!_IRLaserLightListed && (_IRLaserLights.Length > 0 || _IRLaserLightObjects > 0))
            {
                _IRLaserLightListed = true;
                var names = new System.Collections.Generic.List<string>();
                                try
                {
                    var listProp = weapon.GetType().GetProperty("IRLaserLights")?.GetValue(weapon);
                    if (listProp == null) listProp = weapon.GetType().GetField("IRLaserLights")?.GetValue(weapon);
                    var en = listProp as System.Collections.IEnumerable;
                    if (en != null)
                        foreach (var gObj in en)
                        {
                            var go = gObj as UnityEngine.GameObject;
                            if (go != null) names.Add($"{go.name} (active {go.activeSelf})");
                        }
                }
                catch { }
                Plugin.Logger.LogInfo($"[Voice] '{weapon.name}': {_IRLaserLights.Length} IRLaserLight script(s), lightState " +
                                      $"{string.Join("/", Array.ConvertAll(_IRLaserLights, l => { var stObj = l.GetType().GetProperty("lightState")?.GetValue(l); if (stObj == null) stObj = l.GetType().GetField("lightState")?.GetValue(l); return stObj != null ? stObj.ToString() : "?"; }))}; IRLaserLight list: {string.Join(", ", names)}");
            }
        }
        var state = 0;
        foreach (var l in _IRLaserLights)
                        if (l != null)
            {
                var stObj = l.GetType().GetProperty("lightState")?.GetValue(l);
                if (stObj == null) stObj = l.GetType().GetField("lightState")?.GetValue(l);
                var ls = 0;
                try { ls = Convert.ToInt32(stObj); } catch { }
                if (ls != 0)
                {
                    state = ls;
                    break;
                }
            }
        // No IRLaserLight script: the gun's IRLaserLight list, on when one of them is switched on
        if (_IRLaserLights.Length == 0 && _IRLaserLightObjects > 0)
                        try
            {
                var listProp = weapon.GetType().GetProperty("IRLaserLights")?.GetValue(weapon);
                if (listProp == null) listProp = weapon.GetType().GetField("IRLaserLights")?.GetValue(weapon);
                var en = listProp as System.Collections.IEnumerable;
                if (en != null)
                    foreach (var gObj in en)
                    {
                        var go = gObj as UnityEngine.GameObject;
                        if (go != null && go.activeSelf) { state = 1; break; }
                    }
            }
            catch { }
        if (state == _IRLaserLightState)
            return;
        if (_IRLaserLightState >= 0 && (state == 0) != (_IRLaserLightState == 0))
            VoiceBridge.IRLaserLight(state != 0);
        if (_IRLaserLightLogs++ < 10)
            Plugin.Logger.LogInfo($"[Voice] IRLaserLight state {_IRLaserLightState} -> {state} ({_IRLaserLights.Length} IRLaserLight part(s) on the gun)");
        _IRLaserLightState = state;
    }
//    }

    // Spoken "activate IRLaserLight" / "turn off IRLaserLight" (VoiceCommands): taps the game's IRLaserLight toggle (IRLaserLightsToggle, mouse
    // Forward = Mouse4, which acts on release) if the IRLaserLight isn't already that way; already so, the callout is said again
    private bool _IRLaserLightKeyDown;

    private void IRLaserLightCommand()
    {
        var cmd = VoiceBridge.TakeIRLaserLightCommand();
        if (cmd == 0)
            return;
        var wantOn = cmd == 1;
        // Can't tell the IRLaserLight's state: press the toggle anyway (the game knows whether there's a IRLaserLight)
        var known = _IRLaserLights.Length > 0 || _IRLaserLightObjects > 0;
        if (known && (_IRLaserLightState > 0) == wantOn)
        {
            VoiceBridge.IRLaserLight(wantOn);
            return;
        }
        TouchKeys.PressKey(KeyCode.Mouse4, true);
        _IRLaserLightKeyDown = true;
        Plugin.Logger.LogInfo($"[VoiceCmd] IRLaserLight {(wantOn ? "on" : "off")}: pressing the IRLaserLight toggle" +
                              (known ? "" : " (IRLaserLight state unknown on this gun)"));
        if (!known)
            VoiceBridge.IRLaserLight(wantOn);
    }

    private void Update()
    {
        using var __t = ModTime.Measure("Haptics");
        // Let go of the IRLaserLight toggle pressed last frame (a tap)
        if (_IRLaserLightKeyDown)
        {
            _IRLaserLightKeyDown = false;
            TouchKeys.PressKey(KeyCode.Mouse4, false);
        }
        // (The IRLaserLight callout and the spoken IRLaserLight command ride on the same watch, so this runs with vibration off and
        // on the PS5 pad too; Pulse checks Haptics and TouchControls. It needed Touch before, so "IRLaserLight off" was heard
        // and then ignored on the pad, 2026-11-06)
        if (!OpenXRBootstrap.IsRunning)
        {
            _rounds = -1;
            return;
        }
        try
        {
            if (_me == null)
            {
                if (Time.unscaledTime < _nextFind)
                    return;
                _nextFind = Time.unscaledTime + 2f;
                foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<PlayerNetworking>(), FindObjectsSortMode.None))
                {
                    var p = o.TryCast<PlayerNetworking>();
                    if (p != null && p.gameObject.name.Contains("MyPlayer"))
                    {
                        _me = p;
                        break;
                    }
                }
                if (_me == null)
                    return;
            }
            var weapon = _me.activeWeapon != null ? _me.activeWeapon.GetComponent<Weapon>() : null;
            var mag = weapon != null && weapon.gunFunction != null ? weapon.gunFunction.currentMagazine : null;
            if (weapon == null || mag == null)
            {
                _rounds = -1;
                return;
            }
            var rounds = mag.ammoAmount + (weapon.roundInChamber ? 1 : 0);
            var same = weapon.Pointer == _weapon && mag.Pointer == _mag && _rounds >= 0;
            if (same && rounds < _rounds && Plugin.HapticsShot.Value > 0f && Plugin.TouchControls.Value)
            {
                var k = Plugin.HapticsShot.Value;
                Pulse(XRNode.RightHand, k, 0.06f);
                if (Plugin.HapticsBothHands.Value)
                    Pulse(XRNode.LeftHand, k * 0.6f, 0.05f);
                if (_shotLogs++ < 3)
                    Plugin.Logger.LogInfo($"[Haptics] Shot: {_rounds} -> {rounds} rounds, controller kick");
            }
            _weapon = weapon.Pointer;
            _mag = mag.Pointer;
            _rounds = rounds;
            WatchIRLaserLight(weapon);
            IRLaserLightCommand();
        }
        catch
        {
            _me = null;
            _rounds = -1;
            _nextFind = Time.unscaledTime + 5f;
        }
    }
}






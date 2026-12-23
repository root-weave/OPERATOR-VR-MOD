using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRInputDevice = UnityEngine.XR.InputDevice;

namespace OperatorVR;

/// <summary>
/// Diagnostics-only input probe for new controller hardware (Steam Frame controllers, 2026-12-21):
/// logs every usage each controller exposes, every value change while you press things, and what the
/// game's Input System sees as the current gamepad. Its log lines are how an unknown control is
/// identified before it is mapped (see systems/Controls-Parity.md).
/// </summary>
public class VRInputProbe : MonoBehaviour
{
    public VRInputProbe(IntPtr ptr) : base(ptr) { }

    private const float ScanEvery = 0.25f;
    private const int MaxLinesPerUsage = 60;

    private float _nextScan;
    private readonly Dictionary<string, string> _last = new();
    private readonly Dictionary<string, int> _lines = new();
    private readonly HashSet<XRNode> _deviceLogged = new();
    private bool _gamepadLogged;
    private string _lastGamepad;

    private void Update()
    {
        using var __t = ModTime.Measure("VRInputProbe");
        if (!OpenXRBootstrap.IsRunning || Time.unscaledTime < _nextScan)
            return;
        _nextScan = Time.unscaledTime + ScanEvery;
        try { Probe(XRNode.LeftHand); } catch (Exception e) { LogOnce("left", $"[Probe] Left: {e.GetType().Name}: {e.Message}"); }
        try { Probe(XRNode.RightHand); } catch (Exception e) { LogOnce("right", $"[Probe] Right: {e.GetType().Name}: {e.Message}"); }
        try { ProbeGamepad(); } catch (Exception e) { LogOnce("gamepad", $"[Probe] Gamepad: {e.GetType().Name}: {e.Message}"); }
    }

    private void Probe(XRNode node)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        var who = node == XRNode.LeftHand ? "Left" : "Right";
        if (!device.isValid)
        {
            LogOnce("no" + who, $"[Probe] {who}: no controller device yet");
            return;
        }
        if (_deviceLogged.Add(node))
            Plugin.Logger.LogInfo($"[Probe] {who} controller: '{device.name}' ({device.manufacturer}), characteristics {device.characteristics}");

        foreach (var usage in KnownUsages)
            Read(device, who, usage);
    }

    // The usages the mod knows about (InputDevice.usages is not exposed through this game's interop)
    private static readonly string[] KnownUsages =
    {
        "IsTracked", "TrackingState", "DevicePosition", "DeviceRotation", "DeviceVelocity",
        "DeviceAngularVelocity", "Trigger", "TriggerButton", "Grip", "GripButton",
        "PrimaryButton", "SecondaryButton", "XButton", "YButton", "Primary2DAxis", "Primary2DAxisClick",
        "Primary2DAxisTouch", "Secondary2DAxis", "Secondary2DAxisClick", "Secondary2DAxisTouch",
        "MenuButton", "ViewButton", "ThumbrestTouch", "LeftBumper", "RightBumper",
        "DpadUp", "DpadDown", "DpadLeft", "DpadRight",
        // Analog / alternative D-pad names (Steam Frame controllers vary by runtime)
        "Dpad", "DPad", "dpad", "DpadX", "DpadY", "DPadX", "DPadY",
        "Trackpad", "Thumbstick", "Joystick", "HapticCapabilities",
    };

    private void Read(XRInputDevice device, string who, string usage)
    {
        string value = null;
        if (XRFeature.Vector2(device.deviceId, usage, out var v2)) value = $"({v2.x:0.00}, {v2.y:0.00})";
        else if (XRFeature.Vector3(device.deviceId, usage, out var v3)) value = $"({v3.x:0.00}, {v3.y:0.00}, {v3.z:0.00})";
        else if (XRFeature.Quaternion(device.deviceId, usage, out var q)) value = $"({q.x:0.00}, {q.y:0.00}, {q.z:0.00}, {q.w:0.00})";
        else if (XRFeature.Float(device.deviceId, usage, out var f)) value = $"{f:0.00}";
        else if (XRFeature.Bool(device.deviceId, usage, out var b)) value = b ? "true" : "false";
        if (value == null)
            return;

        var key = who + " " + usage;
        if (_last.TryGetValue(key, out var was) && was == value)
            return;
        _last[key] = value;
        if (IsDefault(value))
            return;
        _lines.TryGetValue(key, out var n);
        if (n >= MaxLinesPerUsage)
            return;
        _lines[key] = n + 1;
        Plugin.Logger.LogInfo($"[Probe] {who} {usage} = {value}{(n == MaxLinesPerUsage - 1 ? " (further changes not logged)" : "")}");
    }

    private static bool IsDefault(string value) =>
        value == "false" || value == "0.00" || value == "(0.00, 0.00)" ||
        value == "(0.00, 0.00, 0.00)" || value == "(0.00, 0.00, 0.00, 0.00)";

    private void ProbeGamepad()
    {
        var pad = Gamepad.current;
        if (pad == null)
        {
            LogOnce("nopad", "[Probe] Input System: no gamepad is current");
            return;
        }
        if (!_gamepadLogged)
        {
            _gamepadLogged = true;
            Plugin.Logger.LogInfo($"[Probe] Input System gamepad: '{pad.name}' [{pad.layout}]");
            try
            {
                var names = new List<string>();
                foreach (var c in pad.allControls)
                {
                    var p = (c.path ?? "").ToLowerInvariant();
                    if (p.Contains("dpad") || p.Contains("stick") || p.Contains("track") || p.Contains("touch") || p.Contains("menu"))
                        names.Add(c.path);
                }
                Plugin.Logger.LogInfo($"[Probe] Gamepad controls ({pad.allControls.Count}, dpad/stick/touch): " +
                                      string.Join(", ", names));
            }
            catch (Exception e) { Plugin.Logger.LogInfo($"[Probe] Gamepad control dump: {e.GetType().Name}"); }
        }
        var dpad = pad.dpad.ReadValue();
        var state = $"dpad=({dpad.x:0.00}, {dpad.y:0.00}) " +
                    $"leftStick=({pad.leftStick.x.ReadValue():0.00}, {pad.leftStick.y.ReadValue():0.00}) " +
                    $"rightStick=({pad.rightStick.x.ReadValue():0.00}, {pad.rightStick.y.ReadValue():0.00}) " +
                    $"south={pad.buttonSouth.isPressed} east={pad.buttonEast.isPressed} " +
                    $"west={pad.buttonWest.isPressed} north={pad.buttonNorth.isPressed} " +
                    $"L1={pad.leftShoulder.isPressed} R1={pad.rightShoulder.isPressed} " +
                    $"L2={pad.leftTrigger.ReadValue():0.00} R2={pad.rightTrigger.ReadValue():0.00}";
        if (state == _lastGamepad)
            return;
        _lastGamepad = state;
        Plugin.Logger.LogInfo($"[Probe] Gamepad {state}");
    }

    private void LogOnce(string key, string message)
    {
        if (_lines.ContainsKey(key))
            return;
        _lines[key] = 0;
        Plugin.Logger.LogInfo(message);
    }
}

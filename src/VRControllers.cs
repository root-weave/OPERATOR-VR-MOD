using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR;

namespace OperatorVR;

/// <summary>
/// Right-controller IRLaserLight pointer for menus and laptop screens. While VRPointer has a target canvas, a yellow
/// beam comes out of the right controller's aim pose; where it meets the canvas the Windows cursor is moved
/// there (so the existing mouse pointer, arrow and UI clicks all follow it), and the trigger presses the left
/// mouse button. The beam only takes over the cursor when the controller moves, so the mouse still works when
/// the controller is put down. Controllers come from OpenXRInputSetup (Oculus Touch profile).
/// </summary>
public class VRControllers : MonoBehaviour
{
    public VRControllers(IntPtr ptr) : base(ptr) { }

    private const float BeamWidth = 0.004f;
    private const float MaxBeam = 10f;
    // Trigger travel (0..1) that counts as a click, with a lower release point so it doesn't chatter
    private const float PressAt = 0.6f, ReleaseAt = 0.4f;

    [DllImport("user32.dll")] private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002, MOUSEEVENTF_LEFTUP = 0x0004;
    private bool _f8Was;

    private GameObject _beam;
    private bool _pressed;
    private Vector2 _lastUv = new(-1f, -1f);
    private bool _loggedDevice, _loggedNoDevice;
    private IntPtr _beamLoggedFor;
    private int _touchNoteLogs;
    private bool _gripRDown, _gripLDown;
    private float _gripRUntil, _gripLUntil;
    private int _inputLogs, _metricLogs;
    private float _nextHandMetric, _lastHandDistance = -1f;
    internal static bool Seated { get; private set; }
    internal static float HandGap { get; private set; } = -1f;
    internal static string GripSummary => $"grip {(Seated ? "seated" : "free")}{(HandGap >= 0f ? $" {HandGap:0.00} m" : "")}";
    private int _gripLogs, _spotLogs;

    // Grip edges for the same frame (edge buffering): true only on the frame the debounced edge happened
    internal static bool RightGripPressed { get; private set; }
    internal static bool RightGripReleased { get; private set; }
    internal static bool LeftGripPressed { get; private set; }
    internal static bool LeftGripReleased { get; private set; }

    private void Update()
    {
        using var __t = ModTime.Measure("VRControllers");
        // F8: force keyboard/mouse even when the Touch controllers are detected (Controls.ForceKeyboardMouse)
        var f8 = (GetAsyncKeyState(0x77) & 0x8000) != 0;
        if (f8 && !_f8Was)
        {
            Plugin.ForceKeyboardMouse.Value = !Plugin.ForceKeyboardMouse.Value;
            Plugin.Logger.LogInfo($"[Input] Keyboard/mouse forced {(Plugin.ForceKeyboardMouse.Value ? "ON" : "OFF")} (F8, Controls.ForceKeyboardMouse)");
        }
        _f8Was = f8;
        try { MonitorInput(); } catch (Exception e) { Plugin.Logger.LogError($"[Input] {e.GetType().Name}: {e.Message}"); }
        // Playing with a gamepad (Controls.TouchControls off): no IRLaserLight, it would move the pointer the pad drives
        if (!OpenXRBootstrap.IsRunning || !Plugin.TouchActive)
        {
            Hide();
            ReleaseButton();
            _loggedDevice = _loggedNoDevice = false;
            return;
        }

        try
        {
            var target = VRPointer.Target;
            if (target == null || !TryGetAim(out var origin, out var dir, out var trigger))
            {
                Hide();
                ReleaseButton();
                return;
            }

            // Where the beam meets the canvas plane (a world-space canvas faces along -forward)
            var t = target.transform;
            var normal = t.forward;
            var denom = Vector3.Dot(dir, normal);
            var hit = false;
            var hitPoint = origin + dir * MaxBeam;
            var uv = Vector2.zero;
            if (Mathf.Abs(denom) > 1e-4f)
            {
                var dist = Vector3.Dot(t.position - origin, normal) / denom;
                if (dist > 0f && dist < MaxBeam)
                {
                    var p = origin + dir * dist;
                    var rt = target.GetComponent<RectTransform>();
                    var local = rt.InverseTransformPoint(p);
                    var rect = rt.rect;
                    uv = new Vector2((local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height);
                    if (uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f)
                    {
                        hit = true;
                        hitPoint = p;
                    }
                }
            }

            DrawBeam(origin, hitPoint, hit);

            if (hit)
            {
                // Only take over the cursor when the beam has actually moved, so the mouse keeps working
                if ((uv - _lastUv).sqrMagnitude > 0.0015f * 0.0015f)
                {
                    VRPointer.MoveMouseToViewport(uv.x, uv.y);
                    _lastUv = uv;
                }
                // One line per canvas, to see the beam reaching the UI at all
                if (_beamLoggedFor != target.Pointer)
                {
                    _beamLoggedFor = target.Pointer;
                    Plugin.Logger.LogInfo($"[Controllers] Beam on '{target.name}' uv=({uv.x:0.00}, {uv.y:0.00})");
                }
                // With Touch controls on, the trigger already presses the Shoot key (left mouse), which clicks the UI;
                // a second click here would double up
                if (!_pressed && trigger >= PressAt)
                {
                    if (TouchKeys.Active)
                    {
                        if (_touchNoteLogs++ < 3)
                            Plugin.Logger.LogInfo("[Controllers] Trigger pressed; touch controls own the click (not clicking twice)");
                    }
                    else
                    {
                        _pressed = true;
                        Plugin.Logger.LogInfo($"[Controllers] Trigger press at uv=({uv.x:0.00}, {uv.y:0.00}) on '{target.name}'");
                        mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, (UIntPtr)(ulong)TouchKeys.OurInputMark);
                    }
                }
            }
            if (_pressed && trigger <= ReleaseAt)
                ReleaseButton();
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Controllers] {e.GetType().Name}: {e.Message}");
            Hide();
        }
    }

    private void ReleaseButton()
    {
        if (!_pressed)
            return;
        _pressed = false;
        Plugin.Logger.LogInfo("[Controllers] Trigger release");
        mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, (UIntPtr)(ulong)TouchKeys.OurInputMark);
    }

    // Phase 0 metrics: grip registration with a haptic tick, and how far apart the hands are (the
    // two-handed grip distance). Logged only when something changes, and capped.
    private void MonitorInput()
    {
        if (!OpenXRBootstrap.IsRunning)
            return;
        var dr = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        var dl = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        var gr = dr.isValid && XRFeature.Float(dr.deviceId, "Grip", out var vr) ? vr : 0f;
        var gl = dl.isValid && XRFeature.Float(dl.deviceId, "Grip", out var vl) ? vl : 0f;
        GripEdge(XRNode.RightHand, gr, ref _gripRDown, ref _gripRUntil, out var rPressed, out var rReleased);
        GripEdge(XRNode.LeftHand, gl, ref _gripLDown, ref _gripLUntil, out var lPressed, out var lReleased);
        RightGripPressed = rPressed;
        RightGripReleased = rReleased;
        LeftGripPressed = lPressed;
        LeftGripReleased = lReleased;
        try { UpdateGripSpot(gr, gl); } catch (Exception e) { if (_spotLogs++ < 3) Plugin.Logger.LogError($"[Grip] {e.GetType().Name}: {e.Message}"); }
        if (Time.unscaledTime < _nextHandMetric)
            return;
        _nextHandMetric = Time.unscaledTime + 1f;
        if (_metricLogs >= 20)
            return;
        if (!TryGetPose(XRNode.RightHand, out var rp, out _) || !TryGetPose(XRNode.LeftHand, out var lp, out _))
            return;
        var d = Vector3.Distance(rp, lp);
        if (_lastHandDistance >= 0f && Mathf.Abs(d - _lastHandDistance) < 0.05f)
            return;
        _lastHandDistance = d;
        HandGap = d;
        _metricLogs++;
        Plugin.Logger.LogInfo($"[Input] Hands {d:0.00} m apart; grips R {gr:0.00} L {gl:0.00}");
    }

    // Support-hand sweet spot (Phase 2): while the gun is held, a dot sits on the foregrip area - white when
    // the off hand is away, green with a firm "seat" pulse when it comes into range. Hysteresis keeps it from
    // flickering. Distances are logged, so the zone can be tuned against real numbers.
    private void UpdateGripSpot(float gr, float gl)
    {
        var me = LocalPlayer.Get();
        var weapon = me != null ? me.activeWeapon : null;
        var cam = Camera.main;
        if (!OpenXRBootstrap.IsRunning || cam == null || weapon == null || gr < 0.3f)
        {
            Seated = false;
            return;
        }
        if (!TryGetPose(XRNode.LeftHand, out var lh, out _))
            return;
        var wt = weapon.transform;
        // The foregrip area: forward along the weapon from its origin
        var spot = wt.position + wt.forward * 0.22f;
        var d = Vector3.Distance(lh, spot);
        // Seat within 20 cm, let go past 28 cm
        var inZone = Seated ? d < 0.28f : d < 0.20f;
        if (inZone != Seated)
        {
            Seated = inZone;
            if (inZone)
            {
                // The "seat" pulse of the haptic vocabulary
                Haptics.Pulse(XRNode.RightHand, 0.7f, 0.08f);
                Haptics.Pulse(XRNode.LeftHand, 0.7f, 0.08f);
            }
            if (_gripLogs++ < 20)
                Plugin.Logger.LogInfo($"[Grip] Support hand {(inZone ? "seated" : "released")} ({d:0.00} m from the foregrip)");
        }
    }

    // Analog grips rest around 0.4-0.5, so a single threshold chattered (the log showed down 1.00, up 0.50,
    // down 1.00 within a second): press at 0.6, release at 0.35, and 50 ms between accepted edges.
    private void GripEdge(XRNode hand, float value, ref bool down, ref float until, out bool pressed, out bool released)    {
        pressed = released = false;
        var want = down ? value > 0.35f : value > 0.6f;
        if (want == down || Time.unscaledTime < until)
            return;
        down = want;
        until = Time.unscaledTime + 0.05f;
        pressed = want;
        released = !want;
        if (!Plugin.TouchActive)
            return;
        // Haptic vocabulary: grab = short tick, release = soft tick (a confirmed seat later gets a firm pulse)
        Haptics.Pulse(hand, want ? 0.35f : 0.15f, want ? 0.05f : 0.03f);
        if (_inputLogs++ < 20)
            Plugin.Logger.LogInfo($"[Input] {(hand == XRNode.RightHand ? "Right" : "Left")} grip {(want ? "down" : "up")} ({value:0.00})");
    }

    private static bool TryGetPose(XRNode node, out Vector3 pos, out Quaternion rot)
    {
        pos = default;
        rot = Quaternion.identity;
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid)
            return false;
        var id = device.deviceId;
        if (!XRFeature.Vector3(id, "PointerPosition", out pos) || !XRFeature.Quaternion(id, "PointerRotation", out rot))
            if (!XRFeature.Vector3(id, "DevicePosition", out pos) || !XRFeature.Quaternion(id, "DeviceRotation", out rot))
                return false;
        if (!HeadTracking.TryTrackingToWorld(pos, rot, out var wp, out var wr))
            return false;
        pos = wp;
        rot = wr;
        return true;
    }

    /// <summary>Right controller's aim ray in the game world, and its trigger (0..1).</summary>
    private bool TryGetAim(out Vector3 origin, out Vector3 dir, out float trigger)
    {
        origin = dir = default;
        trigger = 0f;
        var device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        if (!device.isValid)
        {
            if (!_loggedNoDevice)
            {
                _loggedNoDevice = true;
                Plugin.Logger.LogInfo("[Controllers] No right controller found yet");
            }
            return false;
        }
        var id = device.deviceId;
        if (!_loggedDevice)
        {
            _loggedDevice = true;
            Plugin.Logger.LogInfo($"[Controllers] Right controller: '{device.name}' ({device.manufacturer}), characteristics {device.characteristics}");
        }

        // Aim pose (along the pointing direction), falling back to the grip pose
        if (!XRFeature.Vector3(id, "PointerPosition", out var pos) ||
            !XRFeature.Quaternion(id, "PointerRotation", out var rot))
        {
            if (!XRFeature.Vector3(id, "DevicePosition", out pos) ||
                !XRFeature.Quaternion(id, "DeviceRotation", out rot))
                return false;
        }
        XRFeature.Float(id, "Trigger", out trigger);

        if (!HeadTracking.TryTrackingToWorld(pos, rot, out origin, out var worldRot))
            return false;
        dir = worldRot * Vector3.forward;
        return true;
    }

    private void DrawBeam(Vector3 from, Vector3 to, bool hit)
    {
        if (_beam == null)
        {
            // Borrow a cube's mesh and the pipeline's default material, without the collider a primitive comes with
            // (it could block the game's own interaction raycasts)
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            var material = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
            UnityEngine.Object.Destroy(tmp);

            _beam = new GameObject("OperatorVR IRLaserLight");
            UnityEngine.Object.DontDestroyOnLoad(_beam);
            _beam.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = _beam.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        var mat = _beam.GetComponent<Renderer>().sharedMaterial;
        var color = hit ? new Color(1f, 0.85f, 0.2f) : new Color(0.6f, 0.6f, 0.6f);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_EmissiveColor"))
            mat.SetColor("_EmissiveColor", color * 2f);

        var length = Vector3.Distance(from, to);
        // Drawn over everything, like the menus it points at
        MenusOnTop.Put(_beam);
        _beam.SetActive(true);
        _beam.transform.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(to - from));
        _beam.transform.localScale = new Vector3(BeamWidth, BeamWidth, length);
    }

    private void Hide()
    {
        if (_beam != null && _beam.activeSelf)
            _beam.SetActive(false);
    }
}




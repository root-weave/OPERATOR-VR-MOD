using Il2CppInterop.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OperatorVR;

/// <summary>
/// All of OPERATOR's menus/HUD are uGUI canvases in ScreenSpaceOverlay, which never reach the headset.
/// While VR runs, turn each one into a world-space panel floating in front of the player's body
/// (follows walking and mouse turning, not head rotation, so the head can look at it).
/// Everything is put back when VR stops.
/// </summary>
public class VRMenus : MonoBehaviour
{
    public VRMenus(IntPtr ptr) : base(ptr) { }

    private class Saved
    {
        public Canvas Canvas;
        public RenderMode Mode;
        public Camera WorldCamera;
        public Vector3 LocalPos;
        public Quaternion LocalRot;
        public Vector3 LocalScale;
        public Vector2 SizeDelta;
        // Pinned where it first appeared (the bench page), until it closes
        public bool Pinned, PinnedToWall;
        public Vector3 PinPos;
        public Quaternion PinRot;
        public float PinnedAt;
        public bool DepthLogged, Hidden;
    }

    // The bench page in use (the nearest bench's, when the game has left another one open too); zero = none
    private static IntPtr s_currentBench;

    /// <summary>Whether this is the bench page in use (true too when only one is open or it isn't known yet).</summary>
    internal static bool IsCurrentBenchPage(Canvas c) =>
        c != null && (s_currentBench == IntPtr.Zero || c.Pointer == s_currentBench);

    // Keyed by native pointer: the same Il2Cpp object can come back as different managed wrappers
    private readonly Dictionary<IntPtr, Saved> _converted = new();

    private static VRMenus s_instance;

    /// <summary>Canvases currently floating as VR panels (for the mouse pointer to target).</summary>
    internal static IEnumerable<Canvas> FloatingCanvases()
    {
        if (s_instance == null)
            yield break;
        foreach (var s in s_instance._converted.Values)
            if (s.Canvas != null)
                yield return s.Canvas;
    }

    /// <summary>The ODG Ops modpack's mission menu, opened from the mission laptop over the laptop session.</summary>
    internal const string OdgOpsMenu = "ODG_OpsMenu";

    /// <summary>Whether a floating menu with this name is showing.</summary>
    internal static bool IsShowing(string name)
    {
        foreach (var c in FloatingCanvases())
            if (c.name == name && c.enabled && c.gameObject.activeInHierarchy)
                return true;
        return false;
    }

    private void Awake() => s_instance = this;
    private float _nextScan;
    private float _nextModPlacementLogAt;
    private bool _wasRunning;

    // F7, not F11: the user's keyboard has no F11
    private const int VK_F7 = 0x76, VK_ESCAPE = 0x1B;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
    private bool _f7Down;
    private bool _escDown;

    // Which canvases are up when ESC is pressed: the pause menu's exact name, so its size boost can target it
    private void LogEscMenus()
    {
        var esc = (GetAsyncKeyState(VK_ESCAPE) & 0x8000) != 0;
        if (!esc || _escDown)
        {
            _escDown = esc;
            return;
        }
        _escDown = true;
        if (!Plugin.Diagnostics.Value)
            return;
        foreach (var kv in _converted)
        {
            var c = kv.Value.Canvas;
            if (c == null || !c.isActiveAndEnabled)
                continue;
            var rt = c.GetComponent<RectTransform>();
            Plugin.Logger.LogInfo($"[Menus] ESC candidate: '{LaptopDiagnostics.Path(c.transform)}' sort={c.sortingOrder} " +
                                  $"w={rt.rect.width * c.transform.lossyScale.x:0.00} m boost={PauseMenuBoost(c):0.00}");
        }
    }
    private int _maskLogs;
    private int _maskBefore;
    private bool _maskSaved;
    // F7 steps through these (metres); small rooms like character customisation put walls closer than 1.5 m
    private static readonly float[] DistanceSteps = { 1.5f, 1.0f, 0.6f };
    // Menus.Width applies at this distance; closer menus shrink so they look the same size
    private const float WidthReferenceDistance = 1.5f;

    private static void CycleDistance()
    {
        var current = Plugin.MenuDistance.Value;
        var next = DistanceSteps[0];
        for (var i = 0; i < DistanceSteps.Length; i++)
            if (current > DistanceSteps[i] + 0.01f)
            {
                next = DistanceSteps[i];
                break;
            }
        Plugin.MenuDistance.Value = next;
        Plugin.Logger.LogInfo($"[Menus] Distance now {next:0.0} m");
    }

    // The health and map screen's backing is a blurred picture of the view behind it (Kamgam BlurredBackgroundImage).
    // On a monitor it's frosted glass; in VR it's one flat copy of the scene hanging in front of the real 3D one,
    // which looked like the world poking through the menu and felt sickening (2026-11-03). In VR each one is switched
    // off and a plain dark backing put in its place (Menus.PlainBackdrops).
    // The type is looked up by name: Unity 6.7 removed the package, and a missing type must not stop the build.
    private readonly HashSet<IntPtr> _plainDone = new();
    private float _nextBackdropScan;
    private static Type s_blurType;
    private bool _blurLooked;

    private void PlainBackdrops()
    {
        if (!Plugin.PlainBackdrops.Value || Time.unscaledTime < _nextBackdropScan)
            return;
        _nextBackdropScan = Time.unscaledTime + 1f;
        if (!_blurLooked)
        {
            _blurLooked = true;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                s_blurType = a.GetType("Kamgam.UGUIBlurredBackground.BlurredBackgroundImage");
                if (s_blurType != null)
                    break;
            }
            if (s_blurType == null)
                Plugin.Logger.LogInfo("[Menus] The game has no blurred menu backdrops any more (Kamgam BlurredBackgroundImage not found); nothing to swap");
        }
        if (s_blurType == null)
            return;
        foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.From(s_blurType), FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var blur = o.TryCast<UnityEngine.UI.Graphic>();
            if (blur == null)
                continue;
            if (_plainDone.Contains(blur.Pointer))
            {
                // The game may switch it back on with the screen
                if (blur.enabled)
                    blur.enabled = false;
                continue;
            }
            _plainDone.Add(blur.Pointer);
            var tint = blur.color;
            blur.enabled = false;
            var go = new GameObject("OperatorVR plain backdrop");
            go.layer = blur.gameObject.layer;
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(blur.transform, false);
            rt.SetAsFirstSibling();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.04f, 0.045f, 0.05f, 0.88f);
            img.raycastTarget = false;
            Plugin.Logger.LogInfo($"[Menus] Blurred backing '{LaptopDiagnostics.Path(blur.transform)}' (tint {tint}) swapped for a plain dark one in VR");
        }
    }

    private void LateUpdate()
    {
        using var __t = ModTime.Measure("VRMenus");
        // Reference state of the attach-point bubbles, logged in flat and VR alike (same hover in both modes =
        // what "visible" looks like vs what we get)
        try { LogSlotMarkerState(); } catch { }
        try { LogPlacementRig(); } catch { }
        try { LogEscMenus(); } catch { }
        try { HudText(); } catch { }
        var running = OpenXRBootstrap.IsRunning;
        if (!running)
        {
            if (_wasRunning)
                RestoreAll();
            _wasRunning = false;
            return;
        }
        _wasRunning = true;

        var f7 = (GetAsyncKeyState(VK_F7) & 0x8000) != 0;
        if (f7 && !_f7Down)
            CycleDistance();
        _f7Down = f7;

        try
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + 0.25f;
                ConvertNewOverlays();
                try { PlainBackdrops(); }
                catch (Exception e) { Plugin.Logger.LogError($"[Menus] plain backdrops: {e.GetType().Name}: {e.Message}"); }
            }
            PlacePanels();
            FlattenMenus();
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Menus] {e.GetType().Name}: {e.Message}");
            _nextScan = Time.unscaledTime + 5f;
        }
    }

    // SlotMarker state of the mod placement screen, in flat and VR, logged when it changes: a flat hover is the
    // reference for what a visible attach bubble looks like (position, size, cull, alpha, layer)
    private float _nextMarkerStateLog;
    private readonly Dictionary<IntPtr, string> _markerStates = new();

    // ---- HUD text: find the overlay text once, then show the configured fields ----
    private TMPro.TextMeshProUGUI _hudText;
    private bool _hudSearched;
    private float _nextHudScan;
    private string _hudLast = "";

    private void HudText()
    {
        if (Time.unscaledTime < _nextHudScan)
            return;
        _nextHudScan = Time.unscaledTime + 2f;
        if (!_hudSearched)
        {
            _hudSearched = true;
            foreach (var t in UnityEngine.Object.FindObjectsOfType<TMPro.TextMeshProUGUI>())
            {
                if (t == null || t.text == null || t.text.IndexOf("BepInEx", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                _hudText = t;
                Plugin.Logger.LogInfo($"[Hud] Text overlay found: '{LaptopDiagnostics.Path(t.transform)}' showing '{t.text}'");
                break;
            }
            if (_hudText == null)
                Plugin.Logger.LogInfo("[Hud] No overlay text containing 'BepInEx' found (yet)");
        }
        if (_hudText == null)
            return;
        var mode = (Plugin.HudTextMode.Value ?? "Gameplay").Trim();
        var text = string.Equals(mode, "Off", StringComparison.OrdinalIgnoreCase)
            ? ""
            : ComposeHud(string.Equals(mode, "Diagnostic", StringComparison.OrdinalIgnoreCase)
                ? Plugin.HudDiagnosticFields.Value
                : Plugin.HudGameplayFields.Value);
        if (text != _hudLast)
        {
            _hudLast = text;
            _hudText.text = text;
        }
    }

    private static string ComposeHud(string fields)
    {
        if (string.IsNullOrEmpty(fields))
            return "";
        var sb = new System.Text.StringBuilder();
        foreach (var raw in fields.Split(','))
        {
            var f = raw.Trim().ToLowerInvariant();
            string v = null;
            switch (f)
            {
                case "gun":
                    var me = LocalPlayer.Get();
                    var w = me != null ? me.c_activeWeapon : null;
                    v = w != null ? w.name.Replace("(Clone)", "") : "no gun";
                    break;
                case "target":
                    var t = VRPointer.Target;
                    v = t != null ? t.name : "no target";
                    break;
                case "grip":
                    v = VRControllers.GripSummary;
                    break;
                case "fps":
                    v = $"{1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime):0} fps";
                    break;
                case "eye":
                    var cam = Camera.main;
                    v = cam != null ? $"eye {cam.transform.position}" : null;
                    break;
                case "firemode":
                case "grenades":
                    // Not wired yet: the game's fields for these are read elsewhere (StatusHud / MagCount)
                    break;
            }
            if (v == null)
                continue;
            if (sb.Length > 0)
                sb.Append("   ");
            sb.Append(v);
        }
        return sb.ToString();
    }

    // V10 placement rig telemetry: the camera it projects through, the canvas it shows and its screen-space
    // knobs - logged in flat and VR alike when they change (Diagnostics only)
    private string _lastRigState = "";
    private float _nextRigLog;

    private void LogPlacementRig()
    {
        if (!Plugin.Diagnostics.Value || Time.unscaledTime < _nextRigLog)
            return;
        _nextRigLog = Time.unscaledTime + 2f;
        try
        {
            var rig = AttachmentSystem.Weapons.WeaponAttachmentPlacementRig.Find();
            if (rig == null)
            {
                if (_lastRigState != "none")
                {
                    _lastRigState = "none";
                    Plugin.Logger.LogInfo("[Rig] V10 placement rig: not found");
                }
                return;
            }
            var cam = rig.Cam;
            var oc = rig.OverlayCanvas;
            var content = rig.UiContent;
            var state = $"cam='{(cam == null ? "-" : cam.name)}' camPixels={(cam == null ? "-" : $"{cam.pixelWidth}x{cam.pixelHeight}")} " +
                        $"overlay='{(oc == null ? "-" : oc.name)}' mode={(oc == null ? "-" : oc.renderMode.ToString())} " +
                        $"overlayScale={(oc == null ? 0f : oc.transform.lossyScale.x):0.00000} " +
                        $"content='{(content == null ? "-" : LaptopDiagnostics.Path(content))}' " +
                        $"snapPercent={rig.SnapScreenPercent:0.00} dragDepth={rig.FreeDragDepth:0.00}";
            if (state != _lastRigState)
            {
                _lastRigState = state;
                Plugin.Logger.LogInfo($"[Rig] V10 placement rig: {state}");
            }
        }
        catch (Exception e)
        {
            if (_lastRigState != "error")
            {
                _lastRigState = "error";
                Plugin.Logger.LogError($"[Rig] {e.GetType().Name}: {e.Message}");
            }
        }
    }

    private void LogSlotMarkerState()
    {
        if (!Plugin.Diagnostics.Value || Time.unscaledTime < _nextMarkerStateLog)
            return;
        _nextMarkerStateLog = Time.unscaledTime + 5f;
        foreach (var c in UnityEngine.Object.FindObjectsOfType<UnityEngine.Canvas>())
        {
            if (c == null || !c.isActiveAndEnabled)
                continue;
            // Any screen that could hold mount markers, in flat and VR: the loadout editor's are not
            // under a canvas named ModPlacement
            var n = c.name;
            if (!n.Contains("ModPlacement") && !n.Contains("Bench") && !n.Contains("Modding") &&
                !n.Contains("Gear") && !n.Contains("Character") && !n.Contains("Inventory"))
                continue;
            var total = 0;
            var active = 0;
            var sb = new System.Text.StringBuilder();
            foreach (var rt in c.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt == null || !rt.name.StartsWith("SlotMarker"))
                    continue;
                total++;
                if (!rt.gameObject.activeInHierarchy)
                    continue;
                active++;
                if (active > 4)
                    continue;
                var cr = rt.GetComponent<CanvasRenderer>();
                var gr = rt.GetComponent<UnityEngine.UI.Graphic>();
                sb.Append($" ['{rt.name}' pos={rt.position} w={(rt.rect.width * rt.lossyScale.x):0.000} " +
                          $"cull={(cr == null ? "?" : cr.cull.ToString())} alpha={(gr == null ? -1f : gr.color.a):0.00} layer={rt.gameObject.layer}]");
            }
            if (total == 0)
                continue;
            var state = $"{active}/{total} mode={c.renderMode}";
            if (_markerStates.TryGetValue(c.Pointer, out var last) && last == state)
                continue;
            _markerStates[c.Pointer] = state;
            Plugin.Logger.LogInfo($"[Menus] SlotMarker state '{LaptopDiagnostics.Path(c.transform)}': {state}{sb}");
        }
        // Family signature: active/total and world-size range, so flat and VR numbers accumulate
        // comparably in the journal over time
        var families = Family("AttachmentControls", Il2CppType.Of<AttachmentSystem.Weapons.AttachmentControls>()) +
                       Family("GearUiControl", Il2CppType.Of<AttachmentSystem.Characters.GearUiControl>());
        if (families.Length > 0 && families != _lastFamilyState)
        {
            _lastFamilyState = families;
            Plugin.Logger.LogInfo($"[Menus] Box families:{families}");
        }
    }

    private string _lastFamilyState = "";

    private static string Family(string label, Il2CppSystem.Type type)
    {
        var total = 0;
        var active = 0;
        var min = float.MaxValue;
        var max = 0f;
        foreach (var o in UnityEngine.Object.FindObjectsByType(type, FindObjectsSortMode.None))
        {
            var comp = o.TryCast<Component>();
            if (comp == null)
                continue;
            total++;
            if (!comp.gameObject.activeInHierarchy)
                continue;
            active++;
            var rt = comp.transform.TryCast<RectTransform>();
            var w = rt != null ? rt.rect.width * rt.lossyScale.x : 0f;
            if (w > 1e-7f)
            {
                min = Mathf.Min(min, w);
                max = Mathf.Max(max, w);
            }
        }
        if (total == 0)
            return "";
        if (min == float.MaxValue)
            min = 0f;
        return $" {label}={active}/{total} w[{min:0.000}..{max:0.000}]";
    }

    // Canvases already looked at and left alone (nested, world-space, or under a camera): skipped without asking the    // game about each one four times a second. Forgotten every 10 s, in case the game switches one to overlay
    private readonly HashSet<IntPtr> _notOverlay = new();
    private float _forgetNotOverlayAt;

    private void ConvertNewOverlays()
    {
        if (Time.unscaledTime >= _forgetNotOverlayAt)
        {
            _forgetNotOverlayAt = Time.unscaledTime + 10f;
            _notOverlay.Clear();
        }
        foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Canvas>(), FindObjectsSortMode.None))
        {
            if (o == null || _converted.ContainsKey(o.Pointer) || _notOverlay.Contains(o.Pointer))
                continue;
            var c = o.TryCast<Canvas>();
            if (c == null)
                continue;
            // Canvases parented under a camera belong to that view (e.g. the mission laptop's screen); leave them
            if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay || c.GetComponentInParent<Camera>() != null)
            {
                _notOverlay.Add(c.Pointer);
                continue;
            }

            var rt = c.GetComponent<RectTransform>();
            var t = c.transform;
            var saved = new Saved
            {
                Canvas = c,
                Mode = c.renderMode,
                WorldCamera = c.worldCamera,
                LocalPos = t.localPosition,
                LocalRot = t.localRotation,
                LocalScale = t.localScale,
                SizeDelta = rt.sizeDelta,
            };
            _converted[c.Pointer] = saved;

            // Overlay canvases are sized to the screen; keep that pixel size on the panel
            c.renderMode = RenderMode.WorldSpace;
            rt.sizeDelta = saved.SizeDelta;

            Plugin.Logger.LogInfo($"[Menus] Floating '{c.name}' ({saved.SizeDelta.x:0}x{saved.SizeDelta.y:0}, sort={c.sortingOrder}) children: {ChildNames(t)}");
        }
    }

    private void PlacePanels()
    {
        var cam = Camera.main;
        if (cam == null)
            return;

        // Diagnostic (throttled): ModPlacementCanvas state can explain why bench mod clicks fail.
        if (Plugin.Diagnostics.Value && Time.unscaledTime >= _nextModPlacementLogAt)
        {
            _nextModPlacementLogAt = Time.unscaledTime + 2f;
            foreach (var cv in UnityEngine.Object.FindObjectsOfType<UnityEngine.Canvas>())
            {
                if (cv == null || !cv.name.Contains("ModPlacement"))
                    continue;
                Plugin.Logger.LogInfo($"[Menus] '{cv.name}': renderMode={cv.renderMode}, root={cv.isRootCanvas}, underCam={cv.GetComponentInParent<Camera>() != null}, active={cv.isActiveAndEnabled}");
            }
        }

        // LateUpdate runs with the game's own camera pose (head pose is only added at render time)
        var ct = cam.transform;
        // The view's yaw, not the game camera's: with hand aim the camera turns with the gun
        var bodyYaw = Quaternion.Euler(0f, HeadTracking.ViewYaw(ct.rotation), 0f);
        var forward = bodyYaw * Vector3.forward;
        var distance = Plugin.MenuDistance.Value;
        var width = Plugin.MenuWidth.Value * distance / WidthReferenceDistance;

        var tabOpen = TabMenuOpen();

        // With more than one bench page open, the one whose bench is nearest you
        var nearestBench = IntPtr.Zero;
        var benchPages = 0;
        var nearestD = float.MaxValue;
        foreach (var kv in _converted)
        {
            var c = kv.Value.Canvas;
            if (c == null || !c.isActiveAndEnabled || !c.name.StartsWith("AttachmentBenchCanvas"))
                continue;
            benchPages++;
            Transform at = null;
            try { var wm = c.GetComponentInParent<AttachmentBench>(true); at = wm != null ? wm.transform : null; } catch { }
            var d = at != null ? Vector3.Distance(ct.position, at.position) : float.MaxValue - 1f;
            if (d < nearestD)
            {
                nearestD = d;
                nearestBench = c.Pointer;
            }
        }
        s_currentBench = IntPtr.Zero;
        foreach (var kv in _converted)
        {
            var c = kv.Value.Canvas;
            if (c != null && c.isActiveAndEnabled && c.name.StartsWith("AttachmentBenchCanvas") &&
                (benchPages < 2 || c.Pointer == nearestBench))
                s_currentBench = c.Pointer;
        }
        if (benchPages < 2)
            nearestBench = IntPtr.Zero;
        var dead = new List<IntPtr>();
        var neededLayers = 0;
        foreach (var kv in _converted)
        {
            var s = kv.Value;
            if (s.Canvas == null)
            {
                dead.Add(kv.Key);
                continue;
            }
            neededLayers |= 1 << s.Canvas.gameObject.layer;

            var t = s.Canvas.transform;
            var pixelsWide = Mathf.Max(1f, s.SizeDelta.x);

            // The mod placement screen: pinned onto the open bench page when there is one (readable, next to the
            // gun), otherwise placed like an ordinary menu. Not matched to the game camera any more - that put its
            // writing across the headset's whole 110Â° view, which was far too large to use. The attach bubbles are
            // put back onto the weapon by VRPointer's ray remap, which works at any panel size.
            if (s.Canvas.name.Contains("ModPlacement"))
            {
                if (!s.Canvas.isActiveAndEnabled)
                    continue;
                if (s.Canvas.renderMode != RenderMode.WorldSpace)
                {
                    s.Canvas.renderMode = RenderMode.WorldSpace;
                    Plugin.Logger.LogInfo("[Menus] 'ModPlacementCanvas' put back to WorldSpace");
                }
                // Head anchor (default): the panel follows your view, so the game camera and the panel
                // move together and moving never shifts the alignment. Bench = stay pinned over the table.
                if (!string.Equals(Plugin.BenchPanelAnchor.Value, "Bench", StringComparison.OrdinalIgnoreCase))
                {
                    var anchorD = distance - SortRank(s.Canvas.sortingOrder) * 0.005f;
                    var anchorScale = width * BenchScreenBoost(s.Canvas) * TabScreenScale(s.Canvas, tabOpen) / pixelsWide;
                    t.SetPositionAndRotation(ct.position + forward * anchorD, bodyYaw);
                    t.localScale = new Vector3(anchorScale, anchorScale, anchorScale);
                    continue;
                }
                Canvas page = null;
                foreach (var v in _converted.Values)
                    if (v.Canvas != null && v.Canvas.Pointer == s_currentBench)
                    {
                        page = v.Canvas;
                        break;
                    }
                if (page != null)
                {
                    var pageT = page.transform;
                    var parentScale = t.parent != null ? Mathf.Max(1e-6f, t.parent.lossyScale.y) : 1f;
                    t.SetPositionAndRotation(pageT.position - pageT.forward * 0.002f, pageT.rotation);
                    t.localScale = Vector3.one * (pageT.lossyScale.y / parentScale);
                    continue;
                }
            }

            // The game's infil map at mission start goes on the mission screen, as a page of it (the user's wish,
            // 2026-11-03), instead of floating in front
            if (MissionScreen.TryPagePose(s.Canvas, s.SizeDelta, out var pagePos, out var pageRot, out var pageWidth))
            {
                t.SetPositionAndRotation(pagePos, pageRot);
                t.localScale = Vector3.one * (pageWidth / pixelsWide);
                continue;
            }
            var scale = width * PauseMenuBoost(s.Canvas) * BenchScreenBoost(s.Canvas) * TabScreenScale(s.Canvas, tabOpen) / pixelsWide;
            // Higher sort orders sit slightly closer so stacked menus don't flicker through each other.
            // Rank rather than raw sortingOrder: sort=100 put a fade 20 cm in front of everything else
            var d = distance - SortRank(s.Canvas.sortingOrder) * 0.005f;

            // The bench page stays where it opened: drawn as part of the room (Menus.WeaponBenchOnTop off), following
            // the view made its boxes slide about behind the gun as the right stick turned (2026-11-03)
            if (s.Canvas.name.StartsWith("AttachmentBenchCanvas"))
            {
                // Only the page of the bench you're at: the game leaves the last bench's page open, and pinned on the
                // wall behind this gun too, its empty list (in the game's brown) covered this page's list ("the dialog
                // boxes were blank" at every bench after the first, 2026-11-10). Any other bench's page is shrunk away
                if (s.Canvas.isActiveAndEnabled && nearestBench != IntPtr.Zero && s.Canvas.Pointer != nearestBench)
                {
                    if (!s.Hidden)
                    {
                        s.Hidden = true;
                        Plugin.Logger.LogInfo($"[Menus] Another bench's page was still open: hidden while you use the nearest one");
                    }
                    s.Pinned = s.PinnedToWall = false;
                    t.localScale = Vector3.zero;
                    continue;
                }
                s.Hidden = false;
                if (!s.Canvas.isActiveAndEnabled)
                    s.Pinned = s.PinnedToWall = false;
                else
                {
                    // On the wall behind the gun once the gun is known (it may take a moment after the page opens)
                    if (!Plugin.WeaponBenchOnTop.Value && !s.PinnedToWall && WeaponBench.TryWallPose(ct.position, out var wallPos, out var wallRot))
                    {
                        s.Pinned = s.PinnedToWall = true;
                        s.PinPos = wallPos;
                        s.PinRot = wallRot;
                        s.PinnedAt = Time.unscaledTime;
                        s.DepthLogged = false;
                        Plugin.Logger.LogInfo($"[Menus] Bench page on the wall behind the gun, {Vector3.Distance(ct.position, wallPos):0.00} m away");
                    }
                    if (!s.Pinned)
                    {
                        s.Pinned = true;
                        s.PinPos = ct.position + forward * d;
                        s.PinRot = bodyYaw;
                    }
                    // Same apparent size as a floating menu at that distance, times Menus.BenchPageSize: the writing is
                    // TextMeshPro (sharp at any size), so in the headset only a bigger page makes it easier to read
                    // (the user, 2026-11-10)
                    var pinScale = Plugin.MenuWidth.Value * Vector3.Distance(ct.position, s.PinPos) / WidthReferenceDistance / pixelsWide
                                   * Mathf.Clamp(Plugin.BenchPageSize.Value, 0.5f, 3f);
                    t.SetPositionAndRotation(s.PinPos, s.PinRot);
                    t.localScale = new Vector3(pinScale, pinScale, pinScale);
                    continue;
                }
            }

            t.SetPositionAndRotation(ct.position + forward * d, bodyYaw);
            t.localScale = new Vector3(scale, scale, scale);
            // worldCamera (the event camera) is owned by VRPointer while VR runs
        }
        foreach (var key in dead)
            _converted.Remove(key);

        // Overlay menus ignore the camera's culling mask, but as world-space panels they don't. Character
        // customisation narrows the mask to the character's layers, which hid its menu (and the dot) in VR.
        // The game sets the whole mask again when it changes views, so nothing needs putting back.
        if ((cam.cullingMask & neededLayers) != neededLayers)
        {
            // The game may reset the mask every frame; don't flood the log
            if (_maskLogs++ < 10)
                Plugin.Logger.LogInfo($"[Menus] Camera wasn't drawing the menu layers (mask 0x{cam.cullingMask:X}); adding 0x{neededLayers:X}");
            // Snapshot once and put it back at stop: the game does NOT always set the whole mask again
            // (the stop log showed 0xDB441FF7, with our bits still in it)
            if (!_maskSaved)
            {
                _maskSaved = true;
                _maskBefore = cam.cullingMask;
            }
            cam.cullingMask |= neededLayers;
        }
    }

    // The in-game Tab menu (health page, and the MAP page, which shows the infil map canvas over it) was small to
    // read. While it's open, the HUD canvas holding HealthUI and the map canvas (child 'Select Infil') are
    // Menus.TabScreenScale times wider; the rest of the time the HUD keeps its size so hints stay in view
    private HealthUI _healthUI;
    private Transform _healthInteractive;
    private float _nextHealthLook;

    private bool TabMenuOpen()
    {
        if ((_healthUI == null || _healthInteractive == null) && Time.unscaledTime >= _nextHealthLook)
        {
            _nextHealthLook = Time.unscaledTime + 2f;
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<HealthUI>(), FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var h = o.TryCast<HealthUI>();
                if (h == null)
                    continue;
                _healthUI = h;
                _healthInteractive = h.transform.Find("Interactive");
                break;
            }
        }
        if (_healthUI == null || !_healthUI.gameObject.activeInHierarchy)
            return false;
        return _healthInteractive != null
            ? _healthInteractive.gameObject.activeInHierarchy
            : Cursor.lockState != CursorLockMode.Locked || Cursor.visible;
    }

    private float TabScreenScale(Canvas c, bool tabOpen)
    {
        var mult = Mathf.Clamp(Plugin.TabScreenScale.Value, 0.5f, 3f);
        if (c.transform.Find("Select Infil") != null)
            return mult;
        if (tabOpen && _healthUI != null && _healthUI.transform.IsChildOf(c.transform))
            return mult;
        return 1f;
    }

    /// <summary>
    /// Bench screens are dense full-screen UIs (3840x1080): at ordinary menu size their writing is tiny. While the
    /// weapon bench is open they grow by Menus.BenchPageSize like the bench page itself. The page and the mod
    /// placement canvas are sized elsewhere (they are pinned together), so they're left out here.
    /// </summary>
    private static float BenchScreenBoost(Canvas c)
    {
        if (!OpenXRBootstrap.IsRunning || c == null)
            return 1f;
        var n = c.name;
        if (n.StartsWith("AttachmentBenchCanvas"))
            return 1f;
        var benchScreen = n.Contains("Mag Manager") || n.Contains("MagManager") || n.Contains("Sling") || n.Contains("ModPlacement");
        return benchScreen ? Mathf.Clamp(Plugin.BenchPageSize.Value, 0.5f, 3f) : 1f;
    }

    // The pause / ESC menu (and the rest of the PlayMenu screens) read a little small: 25% bigger now
    private static float PauseMenuBoost(Canvas c)
    {
        if (!OpenXRBootstrap.IsRunning || c == null)
            return 1f;
        for (var t = c.transform; t != null; t = t.parent)
            if (t.name == "PlayMenu")
                return 1.35f;
        return 1f;
    }

    // The bench's magazine manager showed an empty list in VR: its entries (made by the game when the page opens) sat
    // 24,582 page units (~15 m) off the page (log, 2026-11-01). On a flat screen an overlay canvas ignores depth; as a
    // floating panel in VR, anything off its surface is somewhere else in the room, here behind the player. Once a
    // second, any part of a floating menu that's more than a unit off its surface is put back onto it
    private float _nextFlatten;
    private int _flattenLogs;

    private void FlattenMenus()
    {
        if (Time.unscaledTime < _nextFlatten)
            return;
        _nextFlatten = Time.unscaledTime + 1f;
        foreach (var s in _converted.Values)
        {
            var c = s.Canvas;
            if (c == null || !c.isActiveAndEnabled)
                continue;
            var page = c.transform;
            // Parents come before their children, so a moved parent takes its children with it
            foreach (var rt in c.GetComponentsInChildren<RectTransform>(false))
            {
                if (c.name.Contains("ModPlacement"))
                    continue;
                if (rt == null || rt.Pointer == page.Pointer)
                    continue;
                var local = page.InverseTransformPoint(rt.position);
                // Only parts well off the page: the bench's 'Collapse Toggle' sits 5 units off, the game puts it back
                // each time, and correcting it every second made it flicker. The broken ones were thousands off
                if (Mathf.Abs(local.z) <= 50f)
                    continue;
                rt.position = page.TransformPoint(new Vector3(local.x, local.y, 0f));
                if (_flattenLogs++ < 20)
                    Plugin.Logger.LogInfo($"[Menus] '{c.name}': '{rt.name}' was {local.z:0} units off the page; put back on it");
            }
        }
    }

    private int SortRank(int sortingOrder)
    {
        var rank = 0;
        var seen = new HashSet<int>();
        foreach (var s in _converted.Values)
        {
            if (s.Canvas == null)
                continue;
            var order = s.Canvas.sortingOrder;
            if (order < sortingOrder && seen.Add(order))
                rank++;
        }
        return rank;
    }

    private static string ChildNames(Transform t)
    {
        var names = new List<string>();
        for (var i = 0; i < t.childCount && names.Count < 12; i++)
        {
            var child = t.GetChild(i);
            names.Add(child.gameObject.activeSelf ? child.name : $"({child.name})");
        }
        return names.Count == 0 ? "none" : string.Join(", ", names);
    }

    private void RestoreAll()
    {
        // The camera mask exactly as it was before we touched it (the game doesn't always reset it)
        if (_maskSaved)
        {
            _maskSaved = false;
            var cam = Camera.main;
            if (cam != null)
                cam.cullingMask = _maskBefore;
        }
        foreach (var s in _converted.Values)
        {
            if (s.Canvas == null)
                continue;
            try
            {
                s.Canvas.renderMode = s.Mode;
                s.Canvas.worldCamera = s.WorldCamera;
                var t = s.Canvas.transform;
                t.localPosition = s.LocalPos;
                t.localRotation = s.LocalRot;
                t.localScale = s.LocalScale;
                s.Canvas.GetComponent<RectTransform>().sizeDelta = s.SizeDelta;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning($"[Menus] Could not restore a canvas: {e.Message}");
            }
        }
        Plugin.Logger.LogInfo($"[Menus] Restored {_converted.Count} menus to normal");
        _converted.Clear();
    }
}





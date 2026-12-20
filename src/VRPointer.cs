using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace OperatorVR;

/// <summary>
/// Lets the normal mouse drive whichever menu you're using in VR. The target canvas (a floating
/// menu, or a mission laptop screen) gets a hidden orthographic camera that frames it exactly, set as
/// its event camera, so the mouse's position on the monitor maps 1:1 onto the panel. A dot is drawn
/// on the panel where the mouse points.
/// </summary>
public class VRPointer : MonoBehaviour
{
    public VRPointer(IntPtr ptr) : base(ptr) { }

    private const float LaptopRange = 2.5f;
    // The bench's weapon sits about 0.7 m from the eye; the arrow is drawn nearer than that there
    private const float BenchArrowDistance = 0.45f;

    private Camera _uiCam;
    private Canvas _cursorCanvas;
    private RectTransform _cursorDot;

    private Canvas _target;
    private static VRPointer s_instance;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Awake() => s_instance = this;
    private IntPtr _sizedFor, _sizeLogged;
    private float _arrowScale = 1f;
    // Original event cameras of canvases we took over, keyed by native pointer
    private readonly Dictionary<IntPtr, (Canvas canvas, Camera cam)> _origCams = new();
    private float _nextLaptopScan;
    private readonly List<Canvas> _laptops = new();
    private bool _wasRunning;
    // Click catchers of other floating menus that we switched off while the mouse drives another one
    private readonly Dictionary<IntPtr, GraphicRaycaster> _raycastersOff = new();
    private int _raycasterLogs;

    private bool _modPressWas;
    private int _modPressLogs;
    private int _lastMarkerCount = -1;
    private IntPtr _markersFor;
    private float _nextMarkerScan;
    private readonly List<Transform> _markers = new();
    private readonly List<Transform> _layTargets = new();
    private Canvas _modCanvas;
    private float _nextModProbe;
    private static bool s_eyeMode;
    private bool _eyeModeLogged;
    private AttachmentBench _bench;
    private string _lastSpace = "";

    // The camera the current target's raycasts (and cursor) go through
    private Camera _targetEventCam;

    private void LateUpdate()
    {
        // Awake is hidden from Il2Cpp (its conversion was part of the registration crash), so install here
        s_instance = this;
        using var __t = ModTime.Measure("VRPointer");
        var running = OpenXRBootstrap.IsRunning;
        if (!running)
        {
            if (_wasRunning)
                ReleaseAll();
            _wasRunning = false;
            return;
        }
        _wasRunning = true;

        try
        {
            EnsureObjects();

            var target = PickTarget();
            if (target == null || !SameCanvas(target, _target))
            {
                if (target != null)
                {
                    Plugin.Logger.LogInfo($"[Pointer] Mouse now drives '{target.name}' (sort={target.sortingOrder}, because of '{FirstSelectable(target)}')");
                    // The hidden Windows cursor is often left at a window edge; start laptops in the middle
                    if (target.name.Contains("DreamOS"))
                        CenterMouse();
                }
                else if (_target != null)
                    Plugin.Logger.LogInfo($"[Pointer] Mouse no longer drives '{_target.name}'");
                _target = target;
            }

            if (_target == null)
            {
                RestoreRaycasters();
                _cursorCanvas.gameObject.SetActive(false);
                return;
            }

            FrameTarget(_target);
            PlaceCursor(_target);
            SetRigCamera(_target);
            LogModPress(_target);
            FixModMarkers(_target);
            MagManagerBack(_target);
            if (Plugin.Diagnostics.Value) LogBenchDrag(_target);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Pointer] {e.GetType().Name}: {e.Message}");
        }
    }

    // The magazine manager's Back button (2026-11-11, the user: "when you press back, clicking on back isn't doing
    // anything"; the log had a click on 'refill mags button' but never one on Back). A press with the arrow on Back now
    // closes the manager itself if the game hasn't a moment later. Each press there is logged with what's under the arrow
    private bool _mmLmbWas;
    private float _mmCloseAt = -1f;
    private Canvas _mmCanvas;
    private int _mmLogs;

    // Hidden from Il2Cpp: ClassInjector converts every instance method's signature at plugin load, and
    // UnityEngine.Canvas has no native class pointer yet at that point (NullReferenceException in ConvertMethodInfo,
    // which aborted the rest of Plugin.Load()). Managed code still calls these normally.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void MagManagerBack(Canvas target)
    {
        if (_mmCloseAt > 0f && Time.unscaledTime >= _mmCloseAt)
        {
            _mmCloseAt = -1f;
            try
            {
                if (_mmCanvas != null && _mmCanvas.gameObject.activeInHierarchy)
                {
                    var wm = _mmCanvas.GetComponentInParent<AttachmentBench>();
                    if (wm != null)
                    {
//                        wm.CloseMagManager();
                        Plugin.Logger.LogInfo("[Pointer] Mag manager Back: the game didn't close it, closed it directly");
                    }
                }
            }
            catch (Exception e) { Plugin.Logger.LogWarning($"[Pointer] Mag manager Back: {e.GetType().Name}: {e.Message}"); }
        }
        if (target == null || !target.name.Contains("MagManager"))
        {
            _mmLmbWas = false;
            return;
        }
        var lmb = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
        if (lmb && !_mmLmbWas)
        {
            TryGetMouseViewport(out var nx, out var ny);
            var under = GraphicNameUnderMouse(target, nx, ny);
            if (_mmLogs++ < 30)
                Plugin.Logger.LogInfo($"[Pointer] Mag manager press at ({nx:0.00}, {ny:0.00}): under the arrow '{under}'");
            if (under.IndexOf("close", StringComparison.OrdinalIgnoreCase) >= 0 ||
                under.IndexOf("back", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _mmCanvas = target;
                _mmCloseAt = Time.unscaledTime + 0.3f;
            }
        }
        _mmLmbWas = lmb;
    }

    // Temporary (2026-11-01): turning the weapon on the bench stopped working again. The game's DragMouse turns it while
    // the left button is held, if, before the press, the game was told the arrow wasn't over a menu (its canDrag), using
    // the mouse's movement. Each press on the bench page logs what's under the arrow, canDrag, and on release how far
    // the weapon turned
    private bool _benchLmbWas;
    private float _benchYawAtPress;
    private int _benchLogs;
    private DragMouse _drag;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void LogBenchDrag(Canvas target)
    {
        if (!target.name.Contains("AttachmentBench") || _benchLogs >= 20)
            return;
        var lmb = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
        if (lmb == _benchLmbWas)
            return;
        _benchLmbWas = lmb;
        if (_drag == null)
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<DragMouse>(), FindObjectsSortMode.None))
            {
                _drag = o.TryCast<DragMouse>();
                if (_drag != null && _drag.isActiveAndEnabled)
                    break;
            }
        var yaw = _drag != null ? _drag._yRotation : float.NaN;
        _benchLogs++;
        if (lmb)
        {
            _benchYawAtPress = yaw;
            TryGetMouseViewport(out var nx, out var ny);
            Plugin.Logger.LogInfo($"[Pointer] Bench press at ({nx:0.00}, {ny:0.00}): under the arrow '{GraphicNameUnderMouse(target, nx, ny)}', " +
                                  $"game told over a menu {s_overResult}; DragMouse {(_drag == null ? "not found" : $"'{_drag.name}' enabled {_drag.isActiveAndEnabled}, canDrag {_drag.canDrag}, dragging off {_drag.callingDragOff}")}");
        }
        else
            Plugin.Logger.LogInfo($"[Pointer] Bench release: weapon turned {yaw - _benchYawAtPress:0.0}Â° (yaw now {yaw:0.0})");
    }

    // A press while the mod placement UI is driven: log what the arrow is over and what the game's EventSystem
    // would hit there, to see whether clicks land on its buttons at all.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void LogModPress(Canvas target)
    {
        if (target == null || !target.name.Contains("ModPlacement") || _modPressLogs >= 12)
            return;
        var down = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
        if (!down || _modPressWas)
        {
            _modPressWas = down;
            return;
        }
        _modPressWas = true;
        _modPressLogs++;
        try
        {
            TryGetMouseViewport(out var nx, out var ny);
            var under = GraphicNameUnderMouse(target, nx, ny);
            var top = TopGraphicUnderMouse(target, nx, ny);
            var topInfo = "-";
            if (top != null)
            {
                var tc = top.canvas;
                var tgr = tc != null ? tc.GetComponent<GraphicRaycaster>() : null;
                topInfo = $"'{top.name}' canvas='{(tc == null ? "-" : tc.name)}' same={SameCanvas(tc, target)} mode={(tc == null ? "-" : tc.renderMode.ToString())} " +
                          $"raycaster={(tgr == null ? "none" : tgr.enabled ? "on" : "off")} " +
                          $"cam='{(tc == null || tc.worldCamera == null ? "-" : tc.worldCamera.name)}' depth={top.depth}";
            }
            var rootGr = target.GetComponent<GraphicRaycaster>();
            var es = UnityEngine.EventSystems.EventSystem.current;
            var hits = "no EventSystem";
            var direct = "-";
            if (es != null)
            {
                var ped = new UnityEngine.EventSystems.PointerEventData(es);
                ped.position = new Vector2(nx * Screen.width, ny * Screen.height);
                var results = new Il2CppSystem.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                es.RaycastAll(ped, results);
                if (results.Count == 0)
                    hits = "nothing";
                else
                {
                    var sb = new System.Text.StringBuilder();
                    for (var i = 0; i < results.Count && i < 5; i++)
                    {
                        var r = results[i];
                        if (i > 0)
                            sb.Append(" | ");
                        var go = r.gameObject;
                        sb.Append(go == null ? "-" : LaptopDiagnostics.Path(go.transform));
                        if (r.module != null)
                            sb.Append(" via ").Append(r.module.name);
                    }
                    hits = sb.ToString();
                }
                // Call the target's raycaster directly: separates "raycaster math/registry is wrong" from
                // "raycaster isn't in the EventSystem's list"
                try
                {
                    if (rootGr != null)
                    {
                        var own = new Il2CppSystem.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                        rootGr.Raycast(ped, own);
                        var ownTop = own.Count == 0 ? "-" : (own[0].gameObject == null ? "-" : own[0].gameObject.name);
                        direct = $"{own.Count} (top '{ownTop}')";
                    }
                }
                catch (Exception e2) { direct = $"{e2.GetType().Name}: {e2.Message}"; }

                // What the game itself would decide at this point: its IsPointerOverGameObject (we patch it) and the
                // mod placement controller's own "is this screen point covered by the mod screen" test
                string overInfo, covered;
                try { overInfo = es.IsPointerOverGameObject().ToString(); }
                catch (Exception e5) { overInfo = e5.GetType().Name; }
                try
                {
                    AttachmentSystem.Weapons.WeaponAttachmentPlacementController ctrl = null;
                    foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<AttachmentSystem.Weapons.WeaponAttachmentPlacementController>(), FindObjectsSortMode.None))
                    {
                        ctrl = o.TryCast<AttachmentSystem.Weapons.WeaponAttachmentPlacementController>();
                        if (ctrl != null)
                            break;
                    }
                    covered = ctrl == null
                        ? "no controller"
                        : ctrl.CoveredByScreen(new Vector3(nx * Screen.width, ny * Screen.height, 0f)).ToString();
                }
                catch (Exception e6) { covered = $"{e6.GetType().Name}: {e6.Message}"; }
                Plugin.Logger.LogInfo($"[Pointer]   overUI={overInfo} coveredByScreen={covered}");

                // Where the ray goes and whether Unity's own rect test sees the top graphic at this position
                try
                {
                    var cam = _uiCam;
                    var screen = new Vector2(nx * Screen.width, ny * Screen.height);
                    var ray = cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
                    var plane = new Plane(-target.transform.forward, target.transform.position);
                    var hitPlane = plane.Raycast(ray, out var dist);
                    var contains = top != null && RectTransformUtility.RectangleContainsScreenPoint(top.rectTransform, screen, cam);
                    var facing = top != null ? Vector3.Dot(cam.transform.forward, top.transform.forward) : 0f;
                    var registry = UnityEngine.UI.GraphicRegistry.GetRaycastableGraphicsForCanvas(target);
                    Plugin.Logger.LogInfo($"[Pointer]   ray origin={ray.origin} dir={ray.direction} planeHit={hitPlane} dist={(hitPlane ? dist : -1):0.000} " +
                                          $"containsTop={contains} facingDot={facing:0.00} registry={(registry == null ? "null" : "present")} " +
                                          $"gameCamPixels={cam.pixelWidth}x{cam.pixelHeight} screen={Screen.width}x{Screen.height}");
                }
                catch (Exception e3) { Plugin.Logger.LogError($"[Pointer]   ray detail: {e3.GetType().Name}: {e3.Message}"); }

                // Which objects make up the mod UI (to find the attach-point bubbles and their sort)
                if (_modPressLogs <= 3)
                {
                    try
                    {
                        var content = target.transform.Find("UIContent");
                        var treeRoot = content != null ? content : target.transform;
                        Plugin.Logger.LogInfo($"[Pointer]   Mod UI tree under '{LaptopDiagnostics.Path(treeRoot)}':");
                        var lines = 0;
                        DumpTree(treeRoot, 0, ref lines);
                        Plugin.Logger.LogInfo($"[Pointer]   Mod UI tree: {lines} object(s) logged");
                    }
                    catch (Exception e4) { Plugin.Logger.LogError($"[Pointer]   tree dump: {e4.GetType().Name}: {e4.Message}"); }
                }
            }
            Plugin.Logger.LogInfo($"[Pointer] Mod press at ({nx:0.00}, {ny:0.00}) on '{target.name}' (root raycaster={(rootGr == null ? "none" : rootGr.enabled ? "on" : "off")}): under the arrow '{under}' [{topInfo}]; EventSystem hits: {hits}; direct raycaster: {direct}");
            if (_uiCam != null && _modPressLogs <= 3)
                Plugin.Logger.LogInfo($"[Pointer]   UI camera '{_uiCam.name}': ortho={_uiCam.orthographic} pos={_uiCam.transform.position} rot={_uiCam.transform.eulerAngles} " +
                                      $"near={_uiCam.nearClipPlane} far={_uiCam.farClipPlane} aspect={_uiCam.aspect:0.00} targetDisplay={_uiCam.targetDisplay} screen={Screen.width}x{Screen.height} " +
                                      $"pixels={_uiCam.pixelWidth}x{_uiCam.pixelHeight} target='{(_uiCam.targetTexture == null ? "-" : _uiCam.targetTexture.name)}'");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Pointer] Mod press log: {e.GetType().Name}: {e.Message}");
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private static string GraphicNameUnderMouse(Canvas c, float nx, float ny)
    {
        var rt = c.GetComponent<RectTransform>();
        var r = rt.rect;
        var world = rt.TransformPoint(new Vector3(r.xMin + nx * r.width, r.yMin + ny * r.height, 0f));
        string last = "nothing";
        foreach (var g in c.GetComponentsInChildren<Graphic>(false))
        {
            if (g == null || !g.enabled || !g.raycastTarget || g.canvasRenderer.cull || g.color.a < 0.01f)
                continue;
            var grt = g.rectTransform;
            var local = grt.InverseTransformPoint(world);
            if (grt.rect.Contains(new Vector2(local.x, local.y)) && GroupBlocks(g.transform))
                last = g.name;  // later in the hierarchy draws on top
        }
        return last;
    }

    /// <summary>The topmost raycast graphic of the canvas under the mouse (for diagnostics), or null.</summary>
    private static Graphic TopGraphicUnderMouse(Canvas c, float nx, float ny)    {
        var rt = c.GetComponent<RectTransform>();
        var r = rt.rect;
        var world = rt.TransformPoint(new Vector3(r.xMin + nx * r.width, r.yMin + ny * r.height, 0f));
        Graphic last = null;
        foreach (var g in c.GetComponentsInChildren<Graphic>(false))
        {
            if (g == null || !g.enabled || !g.raycastTarget || g.canvasRenderer.cull || g.color.a < 0.01f)
                continue;
            var grt = g.rectTransform;
            var local = grt.InverseTransformPoint(world);
            if (grt.rect.Contains(new Vector2(local.x, local.y)) && GroupBlocks(g.transform))
                last = g;
        }
        return last;
    }

    // The V10 placement UI has its own projection camera (WeaponAttachmentPlacementRig.Cam, settable through
    // SetCamera). Pointing it at our panel camera makes all of its screen-space work - attach bubbles, the held
    // mod, hover tests - consistent with the panel you actually see, instead of the flat screen.
    private AttachmentSystem.Weapons.WeaponAttachmentPlacementRig _rig;
    private bool _rigCameraSet;
    private bool _rigCamSaved;
    private Camera _rigCamOriginal;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void SetRigCamera(Canvas target)
    {
        if (!Plugin.BenchRigCamera.Value)
            return;
        try
        {
            var want = target != null && target.name.Contains("ModPlacement");
            if (want == _rigCameraSet)
                return;
            if (_rig == null)
                _rig = AttachmentSystem.Weapons.WeaponAttachmentPlacementRig.Find();
            if (_rig == null)
                return;
            if (want)
            {
                if (!_rigCamSaved)
                {
                    _rigCamSaved = true;
                    _rigCamOriginal = _rig.Cam;
                }
                AttachmentSystem.Weapons.WeaponAttachmentPlacementRig.SetCamera(_uiCam);
                _rigCameraSet = true;
                Plugin.Logger.LogInfo($"[Pointer] Modding UI camera set to '{_uiCam.name}' (was '{(_rigCamOriginal == null ? "-" : _rigCamOriginal.name)}')");
            }
            else
            {
                // Exactly what it was before we took over (in flat it is null), not Camera.main
                _rig.Cam = _rigCamOriginal;
                _rigCameraSet = false;
                _rigCamSaved = false;
                var oc = _rig.OverlayCanvas;
                Plugin.Logger.LogInfo($"[Pointer] Modding UI camera restored to '{(_rigCamOriginal == null ? "-" : _rigCamOriginal.name)}'; " +
                                      $"overlay canvas mode={(oc == null ? "-" : oc.renderMode.ToString())}");
                _rigCamOriginal = null;
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Pointer] rig camera: {e.GetType().Name}: {e.Message}");
        }
    }

    // The mod screen is a full-screen overlay UI: the game writes Camera.main.WorldToScreenPoint(...) into world
    // positions for the attach bubbles, the mod buttons and the held mod, which is only correct while the canvas
    // IS the screen. On our floating panel those values are metres away. Each such object is put at the same
    // FRACTION of the panel as it has of the screen - the flat layout, drawn on the panel - so everything stays
    // laid out as on a monitor. Pooled SlotMarker rings are also enlarged and brightened.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void FixModMarkers(Canvas target)
    {
        if (!Plugin.BenchLegacyRemap.Value)
            return;
        if (target == null || !target.name.Contains("ModPlacement"))
            return;
        if (_markersFor != target.Pointer || Time.unscaledTime >= _nextMarkerScan)
        {
            _nextMarkerScan = Time.unscaledTime + 2f;
            _markersFor = target.Pointer;
            _markers.Clear();
            // The whole mod placement system, not just the canvas: the held mod and the button boxes can be
            // siblings of the canvas
            var root = target.transform;
            for (var t = root.parent; t != null; t = t.parent)
                if (t.name.Contains("ModPlacementSystem"))
                {
                    root = t;
                    break;
                }
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null)
                    _markers.Add(tr);
                if (_markers.Count >= 3000)
                    break;
            }
            // Keep the ones parked off the panel (the screen-coordinate signature) for the per-frame pass:
            // checking thousands of transforms every frame was a big frame cost. Entries stay while alive
            // (a remapped object sits on the panel at the scan instant but the game parks it again next frame).
            var keep = new List<Transform>();
            foreach (var tr in _layTargets)
                if (tr != null)
                    keep.Add(tr);
            _layTargets.Clear();
            _layTargets.AddRange(keep);
            var panelForScan = target.GetComponent<RectTransform>();
            foreach (var tr in _markers)
            {
                if (tr == null || _layTargets.Contains(tr))
                    continue;
                try
                {
                    if (Mathf.Abs(panelForScan.InverseTransformPoint(tr.position).z) >= 1f)
                        _layTargets.Add(tr);
                }
                catch { }
                if (_layTargets.Count >= 400)
                    break;
            }
            // The bench, for the held mod
            _bench = null;
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<AttachmentBench>(), FindObjectsSortMode.None))
                {
                    _bench = o.TryCast<AttachmentBench>();
                    if (_bench != null)
                        break;
                }
            }
            catch { }
        }
        var cam = Camera.main;
        if (cam == null)
            return;
        var panelRt = target.GetComponent<RectTransform>();
        var panelRect = panelRt.rect;
        Transform heldT = null;
        try
        {
            var h = _bench != null ? _bench._heldMod : null;
            if (h != null && h.activeInHierarchy)
                heldT = h.transform;
        }
        catch (Exception e) { Plugin.Logger.LogError($"[Pointer] held mod: {e.GetType().Name}: {e.Message}"); }
        // Which pixel space did the game write these screen points in? The cluster sits around the weapon, near
        // the middle of the view: use the space whose centroid lands nearer the middle (the window's pixels, or
        // the XR eye texture's - Unity reports both in different places)
        var sum = Vector2.zero;
        var n = 0;
        foreach (var tr in _layTargets)
        {
            if (tr == null || !tr.gameObject.activeInHierarchy)
                continue;
            var p = tr.position;
            if (Mathf.Abs(panelRt.InverseTransformPoint(p).z) < 1f)
                continue;
            sum += new Vector2(p.x, p.y);
            n++;
        }
        if (heldT != null)
        {
            var hp = heldT.position;
            if (Mathf.Abs(panelRt.InverseTransformPoint(hp).z) >= 1f)
            {
                sum += new Vector2(hp.x, hp.y);
                n++;
            }
        }
        var pixel = new Vector2(Screen.width, Screen.height);
        var space = $"window {pixel.x:0}x{pixel.y:0}";
        if (n > 0)
        {
            var cx = sum.x / n;
            var cy = sum.y / n;
            var winOff = Mathf.Abs(cx / Mathf.Max(1f, pixel.x) - 0.5f) + Mathf.Abs(cy / Mathf.Max(1f, pixel.y) - 0.5f);
            var ew = (float)UnityEngine.XR.XRSettings.eyeTextureWidth;
            var eh = (float)UnityEngine.XR.XRSettings.eyeTextureHeight;
            if (ew > 1f && eh > 1f)
            {
                var eyeOff = Mathf.Abs(cx / ew - 0.5f) + Mathf.Abs(cy / eh - 0.5f);
                if (eyeOff < winOff)
                {
                    pixel = new Vector2(ew, eh);
                    space = $"eye {ew:0}x{eh:0}";
                }
            }
        }

        var remapped = 0;
        var sb = new System.Text.StringBuilder();
        foreach (var tr in _layTargets)
            LayModObject(tr, panelRt, panelRect, pixel, ref remapped, sb);
        if (heldT != null)
            LayModObject(heldT, panelRt, panelRect, pixel, ref remapped, sb);
        if (remapped != _lastMarkerCount || space != _lastSpace)
        {
            _lastMarkerCount = remapped;
            _lastSpace = space;
            Plugin.Logger.LogInfo($"[Pointer] Mod screen objects laid onto the panel ({space}): {remapped}/{_layTargets.Count}{sb}");
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void LayModObject(Transform tr, RectTransform panelRt, Rect panelRect, Vector2 pixel, ref int remapped, System.Text.StringBuilder sb)
    {
        if (tr == null || !tr.gameObject.activeInHierarchy)
            return;
        var before = tr.position;
        // Only objects parked absurdly far off the panel: that's the game writing a screen point here
        if (Mathf.Abs(panelRt.InverseTransformPoint(before).z) < 1f)
            return;
        var nx = before.x / Mathf.Max(1f, pixel.x);
        var ny = before.y / Mathf.Max(1f, pixel.y);
        if (float.IsNaN(nx) || float.IsNaN(ny) || float.IsInfinity(nx) || float.IsInfinity(ny))
            return;
        var pl = new Vector3(panelRect.xMin + Mathf.Clamp01(nx) * panelRect.width,
                             panelRect.yMin + Mathf.Clamp01(ny) * panelRect.height, 0f);
        tr.position = panelRt.TransformPoint(pl);
        remapped++;
        var isMarker = tr.name.StartsWith("SlotMarker");
        var rt = tr.TryCast<RectTransform>();
        // Tiny 16 px rings / buttons are millimetres at panel scale: grow them (display only)
        var ls = tr.lossyScale;
        var wWorld = rt != null ? rt.rect.width * ls.x : 0f;
        var minW = isMarker ? 0.05f : 0.02f;
        if (wWorld > 1e-6f && wWorld < minW)
            tr.localScale *= minW / wWorld;
        if (isMarker && rt != null)
        {
            // Brighten the dim ones (colour still says valid / invalid) and draw them last among siblings
            var gr0 = rt.GetComponent<Graphic>();
            if (gr0 != null && gr0.color.a > 0.01f && gr0.color.a < 0.9f)
                gr0.color = new Color(gr0.color.r, gr0.color.g, gr0.color.b, 0.9f);
            if (rt.parent != null && rt.GetSiblingIndex() != rt.parent.childCount - 1)
                rt.SetAsLastSibling();
        }
        if (remapped <= 6 && Plugin.Diagnostics.Value)
            sb.Append($" ['{tr.name}' {before} -> {tr.position}]");
    }
    // Depth- and line-limited dump of a UI tree, for the log: name, active state, world position and the
    // graphic/canvas details that decide whether something is drawn and clickable
    private static void DumpTree(Transform t, int depth, ref int lines)
    {
        if (t == null || depth > 4 || lines >= 120)
            return;
        var pooled = 0;
        for (var i = 0; i < t.childCount; i++)
        {
            if (lines >= 120)
                return;
            var ch = t.GetChild(i);
            if (ch == null)
                continue;
            // Pooled SlotMarker clones fill the budget; a few is enough
            if (ch.name.StartsWith("SlotMarker") && ++pooled > 3)
                continue;
            lines++;
            var g = ch.GetComponent<Graphic>();
            var cv = ch.GetComponent<Canvas>();
            var info = "";
            if (g != null)
            {
                var rt = g.rectTransform;
                var size = Vector3.Scale(rt.rect.size, rt.lossyScale);
                info = $" graphic alpha={g.color.a:0.00} raycast={g.raycastTarget} size={size.x:0.000}x{size.y:0.000}m";
            }
            if (cv != null)
                info += $" CANVAS mode={cv.renderMode} sort={cv.sortingOrder} cam='{(cv.worldCamera == null ? "-" : cv.worldCamera.name)}'";
            Plugin.Logger.LogInfo($"[Pointer]     {new string(' ', depth * 2)}{ch.name} active={ch.gameObject.activeSelf} pos={ch.position}{info}");
            // Only descend into active branches: inactive ones are what we're trying to explain, not where
            // the visible parts live
            if (ch.gameObject.activeSelf)
                DumpTree(ch, depth + 1, ref lines);
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void EnsureObjects()
    {
        if (_uiCam == null)
        {
            var go = new GameObject("OperatorVR UI Camera");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _uiCam = go.AddComponent<Camera>();
            _uiCam.enabled = false; // never renders; only used for mouse raycasts
            _uiCam.orthographic = true;
            _uiCam.nearClipPlane = 0.01f;
            _uiCam.farClipPlane = 2f;
        }

        // The camera's pixel size must match the window: GraphicRaycaster normalises the mouse's screen
        // point with it (ScreenToViewportPoint), and in VR the plain camera reports the XR eye texture
        // instead - every projected point then missed the buttons. A never-rendered target texture of
        // exactly the screen's size pins pixelWidth/pixelHeight to the window.
        var target = _uiCam.targetTexture;
        if (target == null || target.width != Screen.width || target.height != Screen.height)
        {
            _uiCam.targetTexture = null;
            if (target != null)
                UnityEngine.Object.Destroy(target);
            _uiCam.targetTexture = new RenderTexture(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height), 0)
            {
                hideFlags = HideFlags.DontSave,
            };
        }

        if (_cursorCanvas == null)
        {
            var go = new GameObject("OperatorVR Cursor");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _cursorCanvas = go.AddComponent<Canvas>();
            _cursorCanvas.renderMode = RenderMode.WorldSpace;
            _cursorCanvas.sortingOrder = 32000;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(ArrowW, ArrowH);

            var arrow = new GameObject("Arrow");
            arrow.transform.SetParent(go.transform, false);
            var img = arrow.AddComponent<Image>();
            img.sprite = MakeArrowSprite();
            img.raycastTarget = false;
            _cursorDot = arrow.GetComponent<RectTransform>();
            _cursorDot.sizeDelta = new Vector2(ArrowW, ArrowH);
            // Tip at the canvas origin, so the tip sits exactly where the mouse points
            _cursorDot.pivot = new Vector2(ArrowMargin / (float)ArrowW, 1f - ArrowMargin / (float)ArrowH);
            _cursorDot.anchoredPosition = Vector2.zero;
        }
    }

    // Arrow texture size in pixels (also the cursor canvas's size in its own units)
    private const int ArrowW = 50, ArrowH = 80, ArrowMargin = 2;

    // Classic pointer outline in a 12 x 19 grid, y measured down from the tip
    private static readonly Vector2[] ArrowShape =
    {
        new(0f, 0f), new(0f, 16f), new(4f, 12.5f), new(6.8f, 18.5f), new(9f, 17.5f), new(6.3f, 11.6f), new(11f, 11.6f),
    };

    /// <summary>Yellow arrow with a black outline, drawn into a texture once.</summary>
    private static Sprite MakeArrowSprite()
    {
        var inside = new bool[ArrowW, ArrowH];
        for (var x = 0; x < ArrowW; x++)
            for (var y = 0; y < ArrowH; y++)
            {
                // Texture rows go up from the bottom; the shape is measured down from the top
                // Shape is inset by the outline width so the outline isn't cut off at the edges
                var gx = (x + 0.5f - ArrowMargin) / 4f;
                var gy = (ArrowH - 1 - y + 0.5f - ArrowMargin) / 4f;
                inside[x, y] = InPolygon(gx, gy, ArrowShape);
            }

        var yellow = new Color32(255, 217, 51, 255);
        var black = new Color32(0, 0, 0, 255);
        var clear = new Color32(0, 0, 0, 0);
        var tex = new Texture2D(ArrowW, ArrowH, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (var x = 0; x < ArrowW; x++)
            for (var y = 0; y < ArrowH; y++)
            {
                // Fill = shrunk shape, outline = grown shape minus the fill
                var fill = AllWithin(inside, x, y, 2);
                var outline = AnyWithin(inside, x, y, 2);
                tex.SetPixel(x, y, fill ? yellow : outline ? black : clear);
            }
        tex.Apply();
        tex.hideFlags = HideFlags.DontUnloadUnusedAsset;

        var sprite = Sprite.Create(tex, new Rect(0f, 0f, ArrowW, ArrowH), new Vector2(0f, 1f), 100f);
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sprite;
    }

    private static bool InPolygon(float px, float py, Vector2[] poly)
    {
        var inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            var a = poly[i];
            var b = poly[j];
            if ((a.y > py) != (b.y > py) && px < (b.x - a.x) * (py - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }

    private static bool AllWithin(bool[,] m, int x, int y, int r)
    {
        for (var dx = -r; dx <= r; dx++)
            for (var dy = -r; dy <= r; dy++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= ArrowW || ny >= ArrowH || !m[nx, ny])
                    return false;
            }
        return true;
    }

    private static bool AnyWithin(bool[,] m, int x, int y, int r)
    {
        for (var dx = -r; dx <= r; dx++)
            for (var dy = -r; dy <= r; dy++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < ArrowW && ny < ArrowH && m[nx, ny])
                    return true;
            }
        return false;
    }

    private bool _cursorWasFree = true;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private Canvas PickTarget()
    {
        // 1) Topmost floating menu that has something to click, while the game has the mouse cursor free (menus).
        // In play the game locks and hides it; without this check the infil map's markers (still clickable after the
        // infil was picked) kept the pointer on that canvas all mission, which paused hand aim and turning
        Canvas best = null;
        var cursorFree = Cursor.lockState != CursorLockMode.Locked || Cursor.visible;
        if (cursorFree != _cursorWasFree)
        {
            _cursorWasFree = cursorFree;
            Plugin.Logger.LogInfo($"[Pointer] Game cursor {(cursorFree ? "free" : "locked")} ({Cursor.lockState}, visible {Cursor.visible})");
        }
        // Floating menus all sit in the same place, so with several clickable ones (the Tab menu's MAP page opens the
        // infil map canvas, sort 7, over the HealthUI tabs, sort 1) the topmost one with a button under the arrow wins;
        // otherwise the one already driven stays, else the topmost. Always taking the topmost left the HEALTH tab
        // unclickable once MAP was open
        Canvas under = null, current = null;
        var haveMouse = TryGetMouseViewport(out var nx, out var ny);
        var benchOpen = WeaponBench.Open;
        Canvas modPlacement = null;
        [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
        void Consider(Canvas c, bool prefer = false, bool allowWithoutSelectable = false)
        {
            if (c == null || !c.enabled || !c.gameObject.activeInHierarchy)
                return;
            var selectableOk = HasActiveSelectable(c);
            if (!allowWithoutSelectable && !selectableOk)
                return;
            if (best == null || prefer || c.sortingOrder > best.sortingOrder)
                best = c;
            if (SameCanvas(c, _target))
                current = c;
            if (haveMouse)
            {
                var hit = selectableOk ? SelectableUnderMouse(c, nx, ny) : GraphicUnderMouse(c, nx, ny);
                if (hit && (under == null || prefer || c.sortingOrder > under.sortingOrder))
                    under = c;
            }
        }

        foreach (var c in VRMenus.FloatingCanvases())
        {
            if (!cursorFree && !(benchOpen && c.name.StartsWith("AttachmentBenchCanvas")))
                continue;
            // Defer bench background page so ModPlacementCanvas can take priority when present.
            if (benchOpen && c.name.StartsWith("AttachmentBenchCanvas"))
                continue;
            Consider(c);
        }

        // Weapon mod placement UI is a separate world-space canvas (often named ModPlacementCanvas).
        // It can be the actual clickable mod UI while AttachmentBenchCanvas is just the page/background.
        // Also probe for ModPlacementCanvas directly (some bench states don't flip WeaponBench.Open reliably).
        // Cached for a second: searching every canvas every frame was a big frame cost.
        if (Time.unscaledTime >= _nextModProbe)
        {
            _nextModProbe = Time.unscaledTime + 1f;
            _modCanvas = null;
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Canvas>(), FindObjectsSortMode.None))
            {
                var c = o.TryCast<Canvas>();
                if (c != null && c.name.Contains("ModPlacement") && c.isActiveAndEnabled)
                {
                    _modCanvas = c;
                    break;
                }
            }
        }
        if (_modCanvas != null)
        {
            modPlacement = _modCanvas;
            // Select it when present so pointer camera/raycaster are configured even if no hit-test match.
            Consider(modPlacement, prefer: true, allowWithoutSelectable: true);
            if (Plugin.Diagnostics.Value && _mmLogs < 20 && !SameCanvas(_target, modPlacement))
            {
                _mmLogs++;
                Plugin.Logger.LogInfo($"[Pointer] Saw ModPlacementCanvas active (benchOpen={benchOpen}, selectable={HasActiveSelectable(modPlacement)})");
            }
        }

        if (benchOpen)
        {
            var modPlacementSelected = modPlacement != null &&
                (SameCanvas(best, modPlacement) || SameCanvas(under, modPlacement) || SameCanvas(current, modPlacement));
            if (!modPlacementSelected)
            {
                foreach (var c in VRMenus.FloatingCanvases())
                {
                    if (c != null && c.name.StartsWith("AttachmentBenchCanvas"))
                        Consider(c);
                }
                // Last resort: still target mod placement when bench is open so camera/raycaster are configured.
                if (best == null && modPlacement != null)
                    best = modPlacement;
            }
        }
        // While the left button is held (dragging a bandage onto a limb on the health page) the screen being dragged
        // on keeps the mouse, so the drag isn't cut off by passing over another screen's button
        if (current != null && (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0)
            return current;
        if (under != null)
            return under;
        if (current != null)
            return current;
        if (best != null)
            return best;

        // (bench/cursor fallback handled above)

        // 2) Nearest mission laptop screen within reach, once you're using it (AccessLaptop). Just walking up to one
        // made it the target, and with A as the menu click (and hand aim paused for the pointer) the laptop could
        // no longer be opened and the gun froze
        if (LaptopClickLog.CurrentLaptop == null)
            return null;
        if (Time.unscaledTime >= _nextLaptopScan)
        {
            _nextLaptopScan = Time.unscaledTime + 1f;
            _laptops.Clear();
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Canvas>(), FindObjectsSortMode.None))
            {
                var c = o.TryCast<Canvas>();
                if (c != null && c.isRootCanvas && c.renderMode == RenderMode.WorldSpace && c.name.Contains("DreamOS"))
                    _laptops.Add(c);
            }
        }

        var cam = Camera.main;
        if (cam == null)
            return null;
        Canvas nearest = null;
        var nearestDist = LaptopRange;
        foreach (var c in _laptops)
        {
            if (c == null || !c.enabled || !c.gameObject.activeInHierarchy)
                continue;
            var d = Vector3.Distance(cam.transform.position, c.transform.position);
            if (d < nearestDist)
            {
                nearest = c;
                nearestDist = d;
            }
        }
        return nearest;
    }

    private static bool HasActiveChild(Transform t, string name)
    {
        for (var i = 0; i < t.childCount; i++)
        {
            var child = t.GetChild(i);
            if (child.name == name && child.gameObject.activeInHierarchy)
                return true;
        }
        return false;
    }

    private static bool HasActiveSelectable(Canvas c)
    {
        // The ODG Ops Menu (ODG Ops modpack) draws and hit-tests its own buttons from the mouse's screen position, so
        // it has no Selectables but is clickable all over
        if (c.name == VRMenus.OdgOpsMenu)
            return true;
        // Likewise ODG Quartermaster's Gunsmith on the bench page: it hides the game's buttons and draws its own
        // ('GS_Root'), mapping the mouse through the page's event camera (OdgUi.Skin.Bind), so the page must keep ours
        if (HasActiveChild(c.transform, "GS_Root"))
            return true;
        // Weapon bench mod-placement UI can be a separate canvas with graphics/buttons that don't present as
        // standard Selectables in the same way; treat any active raycast graphic as clickable.
        if (c.name.Contains("ModPlacement"))
        {
            foreach (var g in c.GetComponentsInChildren<Graphic>(false))
                if (g != null && g.enabled && g.raycastTarget && !g.canvasRenderer.cull && g.color.a >= 0.01f && GroupBlocks(g.transform))
                    return true;
        }
        var selectables = c.GetComponentsInChildren<Selectable>(false);
        foreach (var s in selectables)
            if (s.IsInteractable() && NotHiddenByGroup(s))
                return true;
        return false;
    }

    /// <summary>
    /// Whether a clickable thing on this canvas is under the mouse, which maps onto the whole canvas
    /// (the same mapping FrameTarget gives the raycast camera).
    /// </summary>
    private static bool SelectableUnderMouse(Canvas c, float nx, float ny)
    {
        var rt = c.GetComponent<RectTransform>();
        var r = rt.rect;
        var world = rt.TransformPoint(new Vector3(r.xMin + nx * r.width, r.yMin + ny * r.height, 0f));
        foreach (var s in c.GetComponentsInChildren<Selectable>(false))
        {
            if (!s.IsInteractable() || !NotHiddenByGroup(s))
                continue;
            var srt = s.transform.TryCast<RectTransform>();
            if (srt == null)
                continue;
            var local = srt.InverseTransformPoint(world);
            if (srt.rect.Contains(new Vector2(local.x, local.y)))
                return true;
        }
        // Fallback for non-Selectable UIs (e.g. mod placement graphics/buttons).
        return GraphicUnderMouse(c, nx, ny);
    }

    // ---- "Is the mouse over a menu?" for the game (EventSystem.IsPointerOverGameObject) ----
    // The bench's weapon (and the customisation character) rotates on a mouse drag only while that returns false
    // (DragMouse.Update). In VR it never did: with every menu a floating panel, it reported the pointer over UI even
    // over empty space, so the yellow cursor couldn't rotate the weapon. While the mouse drives a floating menu, the
    // answer is ours: over UI only if a visible raycast target of that menu is under the arrow
    private static int s_overFrame = -1;
    private static bool s_overResult;
    private static bool s_overLogged;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    internal static void ApplyPointerOverPatch(HarmonyLib.Harmony harmony)
    {
        try
        {
            var m = HarmonyLib.AccessTools.Method(typeof(UnityEngine.EventSystems.EventSystem),
                nameof(UnityEngine.EventSystems.EventSystem.IsPointerOverGameObject), Type.EmptyTypes);
            harmony.Patch(m, postfix: new HarmonyLib.HarmonyMethod(typeof(VRPointer), nameof(AfterIsPointerOver)));
            Plugin.Logger.LogInfo("[Pointer] hooked EventSystem.IsPointerOverGameObject (drag to rotate on the bench)");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Pointer] IsPointerOverGameObject hook failed: {e.GetType().Name}: {e.Message}");
        }
        // After the game has placed the mod screen's bubbles and boxes, put each one on its own mount point
        try
        {
            var late = HarmonyLib.AccessTools.Method(typeof(AttachmentSystem.Weapons.WeaponAttachmentPlacementController), "LateUpdate");
            harmony.Patch(late, postfix: new HarmonyLib.HarmonyMethod(typeof(VRPointer), nameof(AfterPlacementLateUpdate)));
            Plugin.Logger.LogInfo("[Pointer] hooked WeaponAttachmentPlacementController.LateUpdate (bubbles and boxes at the mounts)");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Pointer] placement LateUpdate hook failed: {e.GetType().Name}: {e.Message}");
        }
        // The move / cycle / remove box cluster is its own component with its own LateUpdate and a rail reference
        try
        {
            var acLate = HarmonyLib.AccessTools.Method(typeof(AttachmentSystem.Weapons.AttachmentControls), "LateUpdate");
            harmony.Patch(acLate, postfix: new HarmonyLib.HarmonyMethod(typeof(VRPointer), nameof(AfterAttachmentControlsLateUpdate)));
            Plugin.Logger.LogInfo("[Pointer] hooked AttachmentControls.LateUpdate (move/cycle/remove boxes at the mounts)");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Pointer] AttachmentControls hook failed: {e.GetType().Name}: {e.Message}");
        }
    }

    // The mod screen lays its bubbles and buttons out in flat-screen coordinates. In VR each one is moved onto
    // the weapon part it belongs to (the rail it names), after the game's own layout - so they sit at the mount
    // points around the gun instead of on the screen-plane. Display only: the click logic is untouched.
    private static float s_nextRailLog;
    private static int s_lastRailCounts = -1;

    private static void AfterPlacementLateUpdate(AttachmentSystem.Weapons.WeaponAttachmentPlacementController __instance)
    {
        if (!OpenXRBootstrap.IsRunning || !Plugin.BenchRigCamera.Value || __instance == null)
            return;
        try
        {
            var shown = 0;
            var markers = __instance.slotMarkers;
            var haveMouse = TryGetMouseViewport(out var mnx, out var mny);
            if (markers != null)
                for (var i = 0; i < markers.Count; i++)
                {
                    var m = markers[i];
                    if (m == null || m.Image == null || m.Rail == null)
                        continue;
                    var img = m.Image;
                    if (!img.gameObject.activeInHierarchy || !img.enabled)
                        continue;
                    // The game parks these at flat-screen coordinates; put them at the same fraction of the
                    // panel as they occupy on the screen - the same mapping the cursor uses, so they align 1:1
                    var markerCanvas = img.canvas;
                    var markerPanel = markerCanvas != null ? markerCanvas.GetComponent<RectTransform>() : null;
                    var raw = img.rectTransform.position;
                    if (s_eyeMode)
                    {
                        // Eye projection: the bubble sits on its mount point, and the cursor (same projection)
                        // meets it exactly
                        img.rectTransform.position = m.Rail.transform.position;
                    }
                    else if (markerPanel != null && Mathf.Abs(markerPanel.InverseTransformPoint(raw).z) >= 1f)
                    {
                        var nx2 = raw.x / Screen.width;
                        var ny2 = raw.y / Screen.height;
                        if (!float.IsNaN(nx2) && !float.IsNaN(ny2))
                        {
                            var pr = markerPanel.rect;
                            var pl2 = new Vector3(pr.xMin + Mathf.Clamp01(nx2) * pr.width,
                                                 pr.yMin + Mathf.Clamp01(ny2) * pr.height, 0f);
                            img.rectTransform.position = markerPanel.TransformPoint(pl2);
                        }
                    }
                    SetWorldWidth(img.rectTransform, 0.0175f);
                    // The game dims them (0.38 flat 0.9): lift only the one under the cursor to full alpha
                    if (haveMouse && markerPanel != null && img.color.a > 0.01f && img.color.a < 0.9f)
                    {
                        var mr = markerPanel.rect;
                        var ml = markerPanel.InverseTransformPoint(img.rectTransform.position);
                        var mouseLocal = new Vector2(mr.xMin + mnx * mr.width, mr.yMin + mny * mr.height);
                        var reach = Mathf.Max(10f, img.rectTransform.rect.width * 0.75f);
                        if (Vector2.Distance(new Vector2(ml.x, ml.y), mouseLocal) < reach)
                            img.color = new Color(img.color.r, img.color.g, img.color.b, 0.9f);
                    }
                    shown++;
                }
            var buttons = __instance.slotButtons;
            if (buttons != null)
                for (var i = 0; i < buttons.Count; i++)
                {
                    var b = buttons[i];
                    if (b == null || b.Slot == null || !b.gameObject.activeInHierarchy)
                        continue;
                    b.transform.position = b.Slot.transform.position + Vector3.up * 0.04f;
                    SetWorldWidth(b.GetComponent<RectTransform>(), 0.02f);
                    shown++;
                }
            var gears = __instance.slotGears;
            if (gears != null)
                for (var i = 0; i < gears.Count; i++)
                {
                    var g = gears[i];
                    if (g == null || g.slot == null || g.rect == null || !g.rect.gameObject.activeInHierarchy)
                        continue;
                    g.rect.position = g.slot.transform.position + Vector3.down * 0.04f;
                    SetWorldWidth(g.rect, 0.02f);
                    shown++;
                }
            if (shown != s_lastRailCounts && Time.unscaledTime >= s_nextRailLog)
            {
                s_lastRailCounts = shown;
                s_nextRailLog = Time.unscaledTime + 1f;
                Plugin.Logger.LogInfo($"[Pointer] Mount markers/boxes shown at the weapon: {shown} " +
                                      $"(markers={(markers == null ? 0 : markers.Count)} buttons={(buttons == null ? 0 : buttons.Count)} gears={(gears == null ? 0 : gears.Count)})");
            }
        }
        catch (Exception e)
        {
            if (s_lastRailCounts != -2)
            {
                s_lastRailCounts = -2;
                Plugin.Logger.LogError($"[Pointer] mount markers: {e.GetType().Name}: {e.Message}");
            }
        }
    }

    // Grow a UI element in world space until it is at least minW metres wide (they are designed for a flat
    // screen; on the panel they are millimetres). Display only.


    // Set an element's world width exactly - both ways, so an element that is too big shrinks too
    private static void SetWorldWidth(Transform t, float width)
    {
        if (t == null || width <= 0f)
            return;
        var rt = t.TryCast<RectTransform>();
        if (rt == null)
            return;
        var w = rt.rect.width * rt.lossyScale.x;
        if (w > 1e-7f)
            rt.localScale *= width / w;
    }

    private static RectTransform PanelOf(Transform t)
    {
        if (t == null)
            return null;
        var c = t.GetComponentInParent<Canvas>();
        return c != null ? c.GetComponent<RectTransform>() : null;
    }

    // A Button is only clicked where its target graphic takes raycasts
    private static void EnsureClickable(UnityEngine.UI.Button b)
    {
        if (b == null)
            return;
        var g = b.targetGraphic;
        if (g != null && !g.raycastTarget)
            g.raycastTarget = true;
    }

    // Put a button's own graphic (what draws AND what clicks) on its rail, fanned out around it, sized to be
    // usable. index 0 = left, 1 = above, 2 = right.
    private static void PlaceBox(UnityEngine.UI.Button b, AttachmentSystem.Weapons.WeaponAttachmentSlot rail, Transform cam, int index)
    {
        if (b == null || rail == null || !b.gameObject.activeInHierarchy)
            return;
        var g = b.targetGraphic;
        var rt = g != null ? g.rectTransform : b.transform.TryCast<RectTransform>();
        // Some buttons keep their graphic on a child that is switched later: fall back to any active one
        if (rt == null || !rt.gameObject.activeInHierarchy)
        {
            rt = null;
            foreach (var cg in b.GetComponentsInChildren<Graphic>(false))
                if (cg != null && cg.gameObject.activeInHierarchy)
                {
                    rt = cg.rectTransform;
                    break;
                }
        }
        if (rt == null)
        {
            if (s_boxLogs < 9 && Plugin.Diagnostics.Value)
            {
                s_boxLogs++;
                Plugin.Logger.LogInfo($"[Pointer] Box '{b.name}': no active graphic (active={b.gameObject.activeInHierarchy}, target='{(g == null ? "-" : g.name)}')");
            }
            return;
        }
        EnsureClickable(b);
        var right = cam != null ? cam.right : Vector3.right;
        var up = cam != null ? cam.up : Vector3.up;
        rt.position = rail.transform.position + right * ((index - 1) * 0.045f) + up * 0.035f;
        SetWorldWidth(rt, 0.02f);
        if (s_boxLogs < 9 && Plugin.Diagnostics.Value)
        {
            s_boxLogs++;
            Plugin.Logger.LogInfo($"[Pointer] Box '{b.name}': placed '{rt.name}' at rail '{rail.name}', " +
                                  $"w={rt.rect.width * rt.lossyScale.x:0.000} m, raycast={(rt.GetComponent<Graphic>() != null && rt.GetComponent<Graphic>().raycastTarget)}");
        }
    }

    private static int s_boxLogs;

    private static int s_acLogs;
    private static float s_nextAcLog;

    // The V10 move / cycle / remove cluster places itself on the flat screen in its own LateUpdate. In VR put it
    // on its rail and keep it big enough to see and click. Display only: the buttons' click handlers are the game's.
    private static void AfterAttachmentControlsLateUpdate(AttachmentSystem.Weapons.AttachmentControls __instance)
    {
        if (!OpenXRBootstrap.IsRunning || !Plugin.BenchRigCamera.Value || __instance == null)
            return;
        try
        {
            var rail = __instance.rail;
            var rect = __instance.rect;
            if (rail == null || rect == null || !rect.gameObject.activeInHierarchy)
                return;
            rect.position = rail.transform.position + Vector3.up * 0.03f;
            SetWorldWidth(rect, 0.02f);
            // The visible square is a child of the container, and it is the child (the button's target graphic)
            // that both draws and takes the click. Put each one on the rail itself so what you see is what you
            // click - the container's position left the squares offset from the clickable rect.
            var camT = Camera.main != null ? Camera.main.transform : null;
            var box = 0;
            PlaceBox(__instance.MoveButton, rail, camT, box++);
            PlaceBox(__instance.CycleButton, rail, camT, box++);
            PlaceBox(__instance.RemoveButton, rail, camT, box++);
            if (s_acLogs < 5 && Time.unscaledTime >= s_nextAcLog)
            {
                s_acLogs++;
                s_nextAcLog = Time.unscaledTime + 5f;
                var diag = "";
                for (var i = 0; i < rect.childCount && i < 6; i++)
                {
                    var ch = rect.GetChild(i);
                    var g = ch.GetComponent<Graphic>();
                    if (g != null)
                        diag += $" [{ch.name} raycast={g.raycastTarget} on={g.enabled} a={g.color.a:0.00}]";
                }
                var es = UnityEngine.EventSystems.EventSystem.current;
                var screen = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
                var ownerCanvas = rect.GetComponentInParent<Canvas>();
                var cam = ownerCanvas != null && ownerCanvas.worldCamera != null ? ownerCanvas.worldCamera : Camera.main;
                var ev = "no EventSystem";
                if (es != null && cam != null)
                {
                    var sp = cam.WorldToScreenPoint(rect.position);
                    var ped = new UnityEngine.EventSystems.PointerEventData(es);
                    ped.position = new Vector2(sp.x, sp.y);
                    var res = new Il2CppSystem.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                    es.RaycastAll(ped, res);
                    ev = res.Count == 0 ? "nothing" : (res[0].gameObject == null ? "-" : res[0].gameObject.name);
                }
                Plugin.Logger.LogInfo($"[Pointer] AttachmentControls at rail '{rail.name}': " +
                                      $"{Vector3.Distance(rect.position, rail.transform.position):0.00} m from it, " +
                                      $"w={rect.rect.width * rect.lossyScale.x:0.000} m, " +
                                      $"move={(__instance.MoveButton != null)} cycle={(__instance.CycleButton != null)} remove={(__instance.RemoveButton != null)}, " +
                                      $"EventSystem at box centre: {ev};{diag}");
            }
        }
        catch (Exception e)
        {
            if (s_acLogs < 5)
            {
                s_acLogs++;
                Plugin.Logger.LogError($"[Pointer] AttachmentControls: {e.GetType().Name}: {e.Message}");
            }
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private static void AfterIsPointerOver(ref bool __result)
    {
        try
        {
            var target = Target;
            if (!OpenXRBootstrap.IsRunning || target == null || target.name.Contains("DreamOS"))
                return;
            if (Time.frameCount != s_overFrame)
            {
                s_overFrame = Time.frameCount;
                s_overResult = TryGetMouseViewport(out var nx, out var ny) && GraphicUnderMouse(target, nx, ny);
            }
            if (__result && !s_overResult && !s_overLogged)
            {
                s_overLogged = true;
                Plugin.Logger.LogInfo($"[Pointer] Arrow over empty space on '{target.name}': the game now sees it as not over a menu (drag works)");
            }
            __result = s_overResult;
        }
        catch { }
    }

    /// <summary>A visible, raycast-target graphic of this canvas is under the mouse (mapped as FrameTarget does).</summary>
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private static bool GraphicUnderMouse(Canvas c, float nx, float ny)
    {
        if (c == null)
            return false;
        var rt = c.GetComponent<RectTransform>();
        var r = rt.rect;
        var world = rt.TransformPoint(new Vector3(r.xMin + nx * r.width, r.yMin + ny * r.height, 0f));
        foreach (var g in c.GetComponentsInChildren<Graphic>(false))
        {
            if (g == null || !g.enabled || !g.raycastTarget || g.canvasRenderer.cull || g.color.a < 0.01f)
                continue;
            var grt = g.rectTransform;
            var local = grt.InverseTransformPoint(world);
            if (!grt.rect.Contains(new Vector2(local.x, local.y)))
                continue;
            if (GroupBlocks(g.transform))
                return true;
        }
        return false;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private static bool GroupBlocks(Transform t)
    {
        foreach (var grp in t.GetComponentsInParent<CanvasGroup>())
        {
            if (!grp.blocksRaycasts || grp.alpha < 0.01f)
                return false;
            if (grp.ignoreParentGroups)
                break;
        }
        return true;
    }

    /// <summary>For the log: which clickable thing made a canvas count as a menu.</summary>
    private static string FirstSelectable(Canvas c)
    {
        foreach (var s in c.GetComponentsInChildren<Selectable>(false))
            if (s.IsInteractable() && NotHiddenByGroup(s))
            {
                var t = s.transform;
                var path = t.name;
                while (t.parent != null && t.parent != c.transform)
                {
                    t = t.parent;
                    path = t.name + "/" + path;
                }
                return path;
            }
        return "-";
    }

    /// <summary>Menus the game hides with a transparent / non-blocking CanvasGroup still count as active objects.</summary>
    private static bool NotHiddenByGroup(Selectable s)
    {
        foreach (var g in s.GetComponentsInParent<CanvasGroup>())
        {
            if (g.alpha < 0.01f || !g.blocksRaycasts)
                return false;
            if (g.ignoreParentGroups)
                break;
        }
        return true;
    }

    /// <summary>Point the hidden camera straight at the canvas so the whole screen maps onto it.</summary>
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void FrameTarget(Canvas target)
    {
        var rt = target.GetComponent<RectTransform>();
        var t = target.transform;
        // The live rect, not sizeDelta: the game resizes its overlay canvases after we snapshot them at
        // conversion, and the buttons (and Unity's hit tests) live in rect space. sizeDelta here put the
        // projected mouse point off every button.
        var rect = rt.rect;
        var scale = t.lossyScale;
        var worldW = rect.width * scale.x;
        var worldH = rect.height * scale.y;
        var center = rt.TransformPoint(rect.center);

        // Two projections for the mod screen (Menus.BenchProjection):
        //  Eye   - the panel camera is locked onto the game camera, so the game's screen-space work (attach
        //          bubbles, held mod, hover) lines up 1:1 with what you see; the panel covers the centre of view
        //  Panel - the whole canvas is mapped onto the panel (readable, bubbles only a flat guide)
        var main = Camera.main;
        var eyeMode = main != null && target.name.Contains("ModPlacement") &&
                      string.Equals(Plugin.BenchProjection.Value, "Eye", StringComparison.OrdinalIgnoreCase);
        if (eyeMode)
        {
            _uiCam.orthographic = false;
            _uiCam.fieldOfView = main.fieldOfView;
            _uiCam.aspect = main.aspect;
            _uiCam.nearClipPlane = 0.01f;
            _uiCam.farClipPlane = 500f;
            _uiCam.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation);
        }
        else
        {
            _uiCam.orthographic = true;
            _uiCam.nearClipPlane = 0.01f;
            _uiCam.farClipPlane = 2f;
            // A world-space canvas faces -forward, so view it from behind its forward vector
            _uiCam.transform.SetPositionAndRotation(center - t.forward * 0.5f, t.rotation);
            _uiCam.orthographicSize = worldH * 0.5f;
            _uiCam.aspect = worldW / Mathf.Max(0.0001f, worldH);
        }
        s_eyeMode = eyeMode;
        if (eyeMode != _eyeModeLogged)
        {
            _eyeModeLogged = eyeMode;
            Plugin.Logger.LogInfo($"[Pointer] Mod screen projection: {(eyeMode ? "Eye (locked to the game camera)" : "Panel")}");
        }
        _targetEventCam = _uiCam;

        if (!_origCams.ContainsKey(target.Pointer))
            _origCams[target.Pointer] = (target, target.worldCamera);
        target.worldCamera = _uiCam;

        // The target's nested child canvases have their own GraphicRaycasters, which the EventSystem asks
        // separately; with no worldCamera of their own they fall back to Camera.main and map the mouse wrong
        // (clicks reached nothing on the bench's mod placement UI). Give each one the same camera.
        foreach (var c in target.GetComponentsInChildren<Canvas>(true))
            SetEventCamera(c, _uiCam);

        // Hand any canvas we're no longer targeting back its own camera
        var release = new List<IntPtr>();
        foreach (var kv in _origCams)
            if (kv.Value.canvas == null || !IsUnder(kv.Value.canvas.transform, target.transform))
                release.Add(kv.Key);
        foreach (var key in release)
            Release(key);

        OnlyTargetTakesClicks(target);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void SetEventCamera(Canvas c, Camera cam)
    {
        if (c == null)
            return;
        if (!_origCams.ContainsKey(c.Pointer))
            _origCams[c.Pointer] = (c, c.worldCamera);
        if (c.worldCamera != cam)
            c.worldCamera = cam;
        var gr = c.GetComponent<GraphicRaycaster>();
        if (gr != null && !gr.enabled)
            gr.enabled = true;
    }

    private static bool IsUnder(Transform t, Transform root)
    {
        while (t != null)
        {
            if (t == root)
                return true;
            t = t.parent;
        }
        return false;
    }

    // In the main menu you couldn't confirm leaving the lobby (2026-11-01): the warning's YES never got the click. The
    // other floating menus keep their click catchers, and with no event camera of their own they use the game camera,
    // whose higher depth puts their hits ahead of the driven menu's. The main menu's 'Flat Canvas' (lobby page, full
    // size, sitting behind) took the clicks in the middle of the view. While the mouse drives one menu, only that one
    // takes clicks
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void OnlyTargetTakesClicks(Canvas target)
    {
        [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
        void Handle(Canvas c)
        {
            if (c == null) return;
            if (SameCanvas(c, target))
            {
                if (_raycastersOff.TryGetValue(target.Pointer, out var own))
                {
                    _raycastersOff.Remove(target.Pointer);
                    if (own != null)
                        own.enabled = true;
                }
                var ownGr = c.GetComponent<GraphicRaycaster>();
                if (ownGr == null)
                    ownGr = c.gameObject.AddComponent<GraphicRaycaster>();
                if (!ownGr.enabled)
                    ownGr.enabled = true;
                return;
            }
            var gr = c.GetComponent<GraphicRaycaster>();
            if (gr == null || !gr.enabled)
                return;
            gr.enabled = false;
            _raycastersOff[c.Pointer] = gr;
            if (_raycasterLogs++ < 20)
                Plugin.Logger.LogInfo($"[Pointer] '{c.name}' stops taking clicks while the mouse drives '{target.name}'");
        }

        foreach (var c in VRMenus.FloatingCanvases())
            Handle(c);
        // ModPlacementCanvas is a separate world-space canvas and may not be in FloatingCanvases().
        foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Canvas>(), FindObjectsSortMode.None))
        {
            var c = o.TryCast<Canvas>();
            if (c != null && c.name.Contains("ModPlacement"))
                Handle(c);
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void RestoreRaycasters()
    {
        foreach (var gr in _raycastersOff.Values)
            if (gr != null)
                gr.enabled = true;
        _raycastersOff.Clear();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] private static extern bool ScreenToClient(IntPtr hWnd, ref POINT p);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hWnd, out RECT r);
    [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
    private const int VK_LBUTTON = 0x01;

    /// <summary>The canvas the mouse currently drives (floating menu or laptop screen), or null.</summary>
    internal static Canvas Target => s_instance == null ? null : s_instance._target;

    /// <summary>Whether the arrow is over a visible part of the menu it drives now (false over empty space).</summary>
    internal static bool ArrowOverMenu()
    {
        var t = Target;
        return t != null && TryGetMouseViewport(out var nx, out var ny) && GraphicUnderMouse(t, nx, ny);
    }

    /// <summary>Puts the Windows cursor at a point given as 0..1 across the game window (bottom-left origin), the reverse of TryGetMouseViewport.</summary>
    internal static void MoveMouseToViewport(float nx, float ny)
    {
        var hwnd = GetActiveWindow();
        if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out var r))
            return;
        var p = new POINT
        {
            X = Mathf.RoundToInt(Mathf.Clamp01(nx) * (r.Right - r.Left)),
            Y = Mathf.RoundToInt((1f - Mathf.Clamp01(ny)) * (r.Bottom - r.Top)),
        };
        if (!ClientToScreen(hwnd, ref p))
            return;
        // While the click is held (dragging), move there as a real mouse movement first: placing the cursor alone
        // gives the game no mouse movement, and its drags read that (the bench's weapon turn, and the health screen's
        // medication couldn't be dragged onto the body, 2026-11-04). Then place it exactly (pointer speed settings
        // can scale the movement)
        // (Not on the weapon bench: the controller swing turns the weapon there, and both would turn it twice)
        if (!WeaponBench.Open && (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0 && GetCursorPos(out var now))
        {
            // Scaled up (Menus.IRLaserLightDragSpeed): at 1 the medication trailed behind the IRLaserLight ("a bit slow", 2026-11-04)
            var gain = Mathf.Max(0.1f, Plugin.IRLaserLightDragSpeed.Value);
            var dx = Mathf.RoundToInt((p.X - now.X) * gain);
            var dy = Mathf.RoundToInt((p.Y - now.Y) * gain);
            if (dx != 0 || dy != 0)
            {
                TouchKeys.MoveMouse(dx, dy);
                if (!s_dragMoveLogged)
                {
                    s_dragMoveLogged = true;
                    Plugin.Logger.LogInfo("[Pointer] Dragging with the IRLaserLight: sending real mouse movement while the click is held");
                }
            }
        }
        SetCursorPos(p.X, p.Y);
    }

    private static bool s_dragMoveLogged;

    internal static void CenterMouse()
    {
        var hwnd = GetActiveWindow();
        if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out var r))
            return;
        var p = new POINT { X = (r.Right - r.Left) / 2, Y = (r.Bottom - r.Top) / 2 };
        if (ClientToScreen(hwnd, ref p) && SetCursorPos(p.X, p.Y))
            Plugin.Logger.LogInfo($"[Pointer] Mouse moved to the middle of the window ({p.X}, {p.Y})");
    }

    /// <summary>
    /// Mouse position as 0..1 across the game window (bottom-left origin, like Unity). Read from Windows
    /// because the game runs on the new Input System, where the legacy Input.mousePosition may throw.
    /// </summary>
    private static bool TryGetMouseViewport(out float nx, out float ny)
    {
        nx = ny = 0.5f;
        var hwnd = GetActiveWindow();
        if (hwnd == IntPtr.Zero || !GetCursorPos(out var p) || !ScreenToClient(hwnd, ref p) || !GetClientRect(hwnd, out var r))
            return false;
        var w = Math.Max(1, r.Right - r.Left);
        var h = Math.Max(1, r.Bottom - r.Top);
        nx = Mathf.Clamp01(p.X / (float)w);
        ny = Mathf.Clamp01(1f - p.Y / (float)h);
        return true;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void PlaceCursor(Canvas target)
    {
        var hasMouse = TryGetMouseViewport(out var nx, out var ny);
        if (!hasMouse)
        {
            // Keep a visible cursor on the active target even when Windows cursor position can't be read.
            nx = 0.5f;
            ny = 0.5f;
        }

        // Same mapping the raycast uses: the mouse viewport point through the panel camera, on the canvas plane
        // (works for both the orthographic panel camera and the eye-locked perspective one)
        var plane = new Plane(-target.transform.forward, target.transform.position);
        var viewRay = _uiCam.ViewportPointToRay(new Vector3(nx, ny, 0f));
        var p = plane.Raycast(viewRay, out var planeDist) && planeDist > 0f
            ? viewRay.GetPoint(planeDist)
            : _uiCam.ViewportToWorldPoint(new Vector3(nx, ny, 0.5f));
        var t = target.transform;
        var panelWidth = target.GetComponent<RectTransform>().rect.width * t.lossyScale.x;
        // Arrow height: 3% of the panel's width, 1-5 cm (a laptop screen is only ~40 cm wide).
        // Only the tip clicks, so it can be small without losing accuracy
        var arrowHeight = Mathf.Clamp(panelWidth * 0.03f, 0.01f, 0.05f);
        // On the mod screen the arrow was bigger than the buttons it must click: keep it well under them
        if (target.name.Contains("ModPlacement"))
            arrowHeight = Mathf.Min(arrowHeight, 0.012f);
        if (_sizedFor != target.Pointer)
        {
            _sizedFor = target.Pointer;
            // Half size on the health screen: the arrow covered the writing on the injured part (2026-11-03)
            _arrowScale = 1f;
            try
            {
                var health = target.GetComponentInChildren<HealthUI>(false);
                if (health != null && health.isActiveAndEnabled)
                    _arrowScale = Plugin.HealthArrowSize.Value;
            }
            catch { }
        }
        arrowHeight *= _arrowScale;
        if (_sizeLogged != target.Pointer)
        {
            _sizeLogged = target.Pointer;
            Plugin.Logger.LogInfo($"[Pointer] '{target.name}' is {panelWidth:0.00} m wide; arrow {arrowHeight * 100f:0.0} cm tall");
        }

        _cursorCanvas.gameObject.SetActive(true);
        // Same layer as the panel: the laptop's sit-down view culls layers the dot was on
        var layer = target.gameObject.layer;
        if (_cursorCanvas.gameObject.layer != layer)
        {
            SetLayer(_cursorCanvas.transform, layer);
            var cam = Camera.main;
            Plugin.Logger.LogInfo($"[Pointer] Dot on layer {layer} ({LayerMask.LayerToName(layer)}); " +
                                  $"main camera draws it: {(cam != null && (cam.cullingMask & (1 << layer)) != 0)}");
        }
        var ct = _cursorCanvas.transform;
        // In front of the panel, far enough to clear a laptop's screen glass
        var at = p - t.forward * 0.008f;
        var s = arrowHeight / ArrowH;
        // On the weapon bench the weapon is held out between you and the page, and the arrow on the page looked to be
        // behind it (2026-11-01: "the yellow cursor was behind the weapon"). There it's drawn nearer, on the same line
        // from the eye and scaled to look the same size, so it's in front of the weapon
        // Only over empty page (where you grab to turn the weapon): over a menu it stays on the page, so you can see
        // what it's on. Brought nearer everywhere, it floated in front of the lists and nothing could be picked out
        // (2026-11-02)
        if (target.name.Contains("AttachmentBench") && Camera.main != null && !GraphicUnderMouse(target, nx, ny))
        {
            // From where the eyes really are (the head pose), not the game camera: in VR the head is off to one side
            // of it, and an arrow brought nearer along the game camera's line showed somewhere other than where it
            // pointed, so menu items couldn't be clicked (2026-11-02)
            var eye = Camera.main.transform.position;
            if (HeadTracking.TryApplyHeadPoseToGameCamera(out var savedPos, out var savedRot))
            {
                eye = Camera.main.transform.position;
                HeadTracking.RestoreGameCameraPose(savedPos, savedRot);
            }
            var dist = Vector3.Distance(eye, at);
            if (dist > BenchArrowDistance)
            {
                var k = BenchArrowDistance / dist;
                at = eye + (at - eye) * k;
                s *= k;
            }
        }
        ct.SetPositionAndRotation(at, t.rotation);
        ct.localScale = new Vector3(s, s, s);
    }

    private static void SetLayer(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        for (var i = 0; i < t.childCount; i++)
            SetLayer(t.GetChild(i), layer);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Release(IntPtr key)
    {
        if (!_origCams.TryGetValue(key, out var entry))
            return;
        _origCams.Remove(key);
        if (entry.canvas != null)
            entry.canvas.worldCamera = entry.cam;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void ReleaseAll()
    {
        foreach (var key in new List<IntPtr>(_origCams.Keys))
            Release(key);
        RestoreRaycasters();
        SetRigCamera(null);
        _target = null;
        if (_cursorCanvas != null)
            _cursorCanvas.gameObject.SetActive(false);
    }

    private static bool SameCanvas(Canvas a, Canvas b) =>
        a != null && b != null && a.Pointer == b.Pointer;
}

















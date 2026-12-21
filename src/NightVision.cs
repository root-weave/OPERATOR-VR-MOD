using System;
// Head-lock and scale apply only to the cosmetic housing (the mount), not functional lens geometry
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace OperatorVR;

/// <summary>
/// Night vision in VR showed as a small box of tubes floating in front of the view, with the night-vision picture only
/// inside the tubes. The game draws the picture on the goggles' lens meshes (NvgLensFollower.LensRenderers, masked by
/// NVGGrainCustomPass), and on a flat screen narrows the view (GameManager.NightVisionFOV) so the lenses fill it; the
/// headset's view can't be narrowed, and the goggles (under 'Cinemachine Camera/NVGs') follow the game's camera, not
/// the head. While the player's goggles are on in VR, the 'NVGs' object is moved under the rendering camera so it
/// follows the head, the lenses are enlarged (Rendering.NightVisionLensScale) to cover the view, and the housing
/// around them is hidden. All put back when the goggles go off or VR stops. Rendering.NightVisionFill.
/// </summary>
public class NightVision : MonoBehaviour
{
    public NightVision(IntPtr ptr) : base(ptr) { }

    private Transform _nvgs;
    private readonly List<Transform> _nvgsAll = new();
    private readonly HashSet<IntPtr> _canvasSeen = new();
    private readonly List<(Transform t, Vector3 scale)> _lenses = new();
    private float _nextCheck;
    private PlayerNetworking _me;

    private bool _gogglesLogged;

    // The NVGs roots stay in the scene while the goggles are off: remembered so the handover on the N
    // edge is instant, without waiting for a scan
    private readonly List<Transform> _knownRoots = new();
    private float _nextRootCache;

    /// <summary>The goggles are on and worn (systems that must lock to the head read this).</summary>
    internal static bool Worn { get; private set; }

    // Immersive (Rendering.NightVisionInVR, on by default): the goggles are worn as they are - one selected
    // device root on a head mount, the parallel variants suppressed, the world visible around it and the IR
    // image through the tubes. Off = no implementation at all, the game's own NVG untouched.
    private static bool ImmersiveOn() =>
        !string.Equals((Plugin.NightVisionInVR.Value ?? "Immersive").Trim(), "Off", StringComparison.OrdinalIgnoreCase);

    private void Update()
    {
        using var __t = ModTime.Measure("NightVision");
        // Every frame: the mount flip animation must be smooth, not once per 0.25 s
        try { UpdateMount(); } catch { }
        try { CacheRoots(); } catch { }
        if (Time.unscaledTime < _nextCheck)
            return;
        _nextCheck = Time.unscaledTime + 0.25f;
        try
        {
            var on = ImmersiveOn();
            var goggles = OpenXRBootstrap.IsRunning && on && GogglesOn();
            Worn = goggles;
            if (goggles != _gogglesLogged)
            {
                _gogglesLogged = goggles;
                Plugin.Logger.LogInfo($"[NVG] Goggles {(goggles ? "on" : "off")} (Rendering.NightVisionInVR={Plugin.NightVisionInVR.Value}){InputAtToggle()}");
                // UX: on means on - scan at once instead of waiting for the 10 s inventory tick
                if (goggles)
                {
                    _nextInventory = 0f;
                    _onAt = Time.unscaledTime;
                    // Instant handover: mount a remembered root right now, before the game's objects
                    // are even active, so the slow native init never shows the wrong presentation first
                    if (_mount == null)
                    {
                        var known = NearestKnownRoot();
                        if (known != null)
                        {
                            MountGoggles(known);
                            SuppressOthers(known);
                        }
                    }
                }
            }
            if (goggles)
            {
                _gogglesOffAt = -1f;
                Inventory();
                ApplyOverrides();
                MountGoggles(_nvgs);
                SetStencil();
                ReticlesOnTop();
                ProbeRegistry();
                if (_mount != null && _mounts > _mountsLogged)
                {
                    _mountsLogged = _mounts;
                    Plugin.Logger.LogInfo($"[NVG] Mounted {Time.unscaledTime - _onAt:0.00} s after the goggles came on");
                }
            }
            else if (_mount != null)
            {
                // A short grace only (UX: 0.5 s), so an accidental double press doesn't unmount
                if (_gogglesOffAt < 0f)
                    _gogglesOffAt = Time.unscaledTime;
                else if (Time.unscaledTime - _gogglesOffAt > 0.5f)
                    UnmountGoggles();
            }
            else
                _gogglesOffAt = -1f;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[NVG] {e.GetType().Name}: {e.Message}");
            _nextCheck = Time.unscaledTime + 10f;
        }
    }
    // Once, when the lenses are filled: what image the game is actually giving the lenses (the material's whole
    // property set), and which NVG passes are on - flat and VR alike, so the two can be compared.
    private int _imageLogs;

    private static string MaterialDump(Material m)
    {
        if (m == null)
            return "-";
        var sb = new System.Text.StringBuilder();
        sb.Append($"'{m.name}' shader '{(m.shader != null ? m.shader.name : "-")}'");
        try
        {
            var sh = m.shader;
            var count = sh != null ? sh.GetPropertyCount() : 0;
            for (var i = 0; i < count; i++)
            {
                var name = sh.GetPropertyName(i);
                try
                {
                    switch (sh.GetPropertyType(i))
                    {
                        case UnityEngine.Rendering.ShaderPropertyType.Texture:
                            var tex = m.GetTexture(name);
                            var rtt = tex != null ? tex.TryCast<RenderTexture>() : null;
                            sb.Append($" {name}='{(tex == null ? "-" : tex.name)}'{(rtt != null ? $" rt {rtt.width}x{rtt.height} created={rtt.IsCreated()}" : "")}");
                            break;
                        case UnityEngine.Rendering.ShaderPropertyType.Color:
                            sb.Append($" {name}={m.GetColor(name)}");
                            break;
                        case UnityEngine.Rendering.ShaderPropertyType.Float:
                        case UnityEngine.Rendering.ShaderPropertyType.Range:
                            sb.Append($" {name}={m.GetFloat(name):0.###}");
                            break;
                        case UnityEngine.Rendering.ShaderPropertyType.Vector:
                            sb.Append($" {name}={m.GetVector(name)}");
                            break;
                    }
                }
                catch { }
            }
        }
        catch (Exception e) { sb.Append($" (dump stopped: {e.GetType().Name})"); }
        return sb.ToString();
    }

    private void LogLensImage()
    {
        if (_imageLogs >= 3)
            return;
        _imageLogs++;
        foreach (var (t, _) in _lenses)
        {
            var r = t != null ? t.GetComponent<Renderer>() : null;
            if (r == null)
                continue;
            // "Oval" as a number: the tube's own bounds aspect (1.00 = circle) and how far it faces off the eye
            var bs = r.bounds.size;
            var lw = bs.x;
            var ratio = bs.y > 1e-7f ? bs.x / bs.y : 0f;
            var camNow = Camera.main;
            var facing = camNow != null ? Vector3.Angle(t.forward, camNow.transform.forward) : 0f;
            Plugin.Logger.LogInfo($"[NVG] Lens '{r.name}': facing {facing:0}° off the eye forward, aspect {ratio:0.00} (1.00 = circle), " +
                                  $"w={lw * 100f:0.0} cm - material {MaterialDump(r.sharedMaterial)}");
        }
        foreach (var f in _nvgs != null ? _nvgs.GetComponentsInChildren<NvgLensFollower>(true) : null)
            if (f != null)
                Plugin.Logger.LogInfo($"[NVG] Lens follower '{f.name}' active={f.isActiveAndEnabled} lenses={f.NumLenses} radius={f.LensRadius:0.000}");
        try
        {
            var passes = new List<string>();
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UnityEngine.Rendering.HighDefinition.CustomPassVolume>(), FindObjectsSortMode.None))
            {
                var v = o.TryCast<UnityEngine.Rendering.HighDefinition.CustomPassVolume>();
                if (v == null || v.customPasses == null)
                    continue;
                foreach (var p in v.customPasses)
                {
                    if (p == null)
                        continue;
                    var n = p.name;
                    var stencil = p.TryCast<NvgLensStencilCustomPass>();
                    if (stencil != null)
                        passes.Add($"'{n}' ({p.GetIl2CppType().Name}) enabled={p.enabled} material {MaterialDump(stencil.material)}");
                    else if (n.IndexOf("NVG", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("IR", StringComparison.Ordinal) >= 0)
                        passes.Add($"'{n}' ({p.GetIl2CppType().Name}) enabled={p.enabled}");
                }
            }
            Plugin.Logger.LogInfo($"[NVG] Custom passes: {(passes.Count == 0 ? "none found" : string.Join(" | ", passes))}");
        }
        catch (Exception e) { Plugin.Logger.LogInfo($"[NVG] Custom passes unreadable: {e.GetType().Name}: {e.Message}"); }
    }
    // ---- Immersive inventory: which device layers are actually worn (NVG models, followers, ECOTI) ----
    private int _inventoryLogs;
    private float _nextInventory;
    private string _lastFollowState = "";

    private void Inventory()
    {
        if (Time.unscaledTime < _nextInventory)
            return;
        _nextInventory = Time.unscaledTime + 10f;
        var cam = Camera.main;
        var lines = new List<string>();
        var followers = new List<string>();
        _nvgs = null;
        _lenses.Clear();
        // Exactly one device root is worn: the one under the rendering camera with the most active lens
        // followers (then the most renderers). The parallel variants are suppressed while it's mounted.
        var roots = new List<Transform>();
        foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Transform>(), FindObjectsSortMode.None))
        {
            var t = o.TryCast<Transform>();
            if (t != null && t.name == "NVGs" && t.gameObject.activeInHierarchy)
                roots.Add(t);
        }
        var bestScore = int.MinValue;
        foreach (var t in roots)
        {
            // Never wear our own output: the mounted NVGs are a child of our mount, and would otherwise
            // be the nearest, highest-scoring candidate every scan (mount on mount)
            if (_mount != null && t.IsChildOf(_mount.transform))
            {
                lines.Add($"candidate '{LaptopDiagnostics.Path(t)}' skipped: it is inside our own mount");
                continue;
            }
            var act = 0;
            foreach (var f in t.GetComponentsInChildren<NvgLensFollower>(true))
                if (f != null && f.isActiveAndEnabled)
                    act++;
            var rend = t.GetComponentsInChildren<Renderer>(false).Length;
            var underMain = cam != null && t.IsChildOf(cam.transform) ? 1 : 0;
            var dist = cam != null ? Vector3.Distance(cam.transform.position, t.position) : 0f;
            // Nearest first among equals: a distant NVG prop must not win over the worn one
            var score = underMain * 1000 + act * 100 + Mathf.Min(rend, 99) - Mathf.RoundToInt(dist * 10f);
            lines.Add($"candidate '{LaptopDiagnostics.Path(t)}' followers={act} renderers={rend} underMain={underMain} dist={dist:0.0} score={score}");
            if (score > bestScore)
            {
                bestScore = score;
                _nvgs = t;
            }
        }
        if (_nvgs != null)
        {
            lines.Add($"SELECTED '{LaptopDiagnostics.Path(_nvgs)}' (score {bestScore})");
            if (_mount != null)
                SuppressOthers(_nvgs);
        }
        foreach (var t in roots)
        {
            foreach (var f in t.GetComponentsInChildren<NvgLensFollower>(true))
                if (f != null)
                {
                    followers.Add($"'{f.name}' active={f.isActiveAndEnabled} lenses={f.NumLenses} r={f.LensRadius:0.0}");
                    if (t.Pointer != (_nvgs != null ? _nvgs.Pointer : IntPtr.Zero))
                        continue;
                    if (f.LensRenderers != null)
                        foreach (var r in f.LensRenderers)
                            if (r != null && r.gameObject.activeInHierarchy)
                                _lenses.Add((r.transform, r.transform.localScale));
                }
            foreach (var r in t.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null || lines.Count > 50)
                    continue;
                var local = cam != null ? Quaternion.Inverse(cam.transform.rotation) * (r.bounds.center - cam.transform.position) : Vector3.zero;
                lines.Add($" part '{r.name}' at ({local.x:+0.00;-0.00},{local.y:+0.00;-0.00},{local.z:+0.00;-0.00}) m " +
                          $"size {r.bounds.size.x:0.000}x{r.bounds.size.y:0.000} shader '{(r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "-")}'");
            }
        }
        foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<global::EcotiController>(), FindObjectsSortMode.None))
        {
            var ec = o.TryCast<global::EcotiController>();
            if (ec != null)
                lines.Add($"ECOTI '{ec.name}' active={ec.isActiveAndEnabled}");
        }
        foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<global::EcotiThermalSource>(), FindObjectsSortMode.None))
        {
            var ts = o.TryCast<global::EcotiThermalSource>();
            if (ts != null)
                lines.Add($"ECOTI thermal source '{ts.name}' active={ts.isActiveAndEnabled}");
        }
        // IR devices on the player (IR laser / widebeam): are they up, on which layer, with which material -
        // they are drawn by the IR OBJECTS pass, and must be visible through the goggles
        try
        {
            var me = LocalPlayer.Get();
            var found = 0;
            if (me != null)
                foreach (var r in me.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null)
                        continue;
                    var rn = r.name;
                    if (rn.IndexOf("laser", StringComparison.OrdinalIgnoreCase) < 0 &&
                        rn.IndexOf("beam", StringComparison.OrdinalIgnoreCase) < 0 &&
                        rn.IndexOf("IR ", StringComparison.Ordinal) < 0)
                        continue;
                    if (found++ >= 8)
                        break;
                    var rm = r.sharedMaterial;
                    lines.Add($"IR device '{rn}' active={r.gameObject.activeInHierarchy} enabled={r.enabled} forcedOff={r.forceRenderingOff} " +
                              $"layer={r.gameObject.layer} shader '{(rm != null && rm.shader != null ? rm.shader.name : "-")}'");
                }
        }
        catch (Exception e) { lines.Add($"IR device scan failed: {e.GetType().Name}"); }
        // The follower state changes (a pano's 3 lenses never being driven) are always reported
        var fsum = string.Join(", ", followers);
        if (fsum != _lastFollowState)
        {
            _lastFollowState = fsum;
            Plugin.Logger.LogInfo($"[NVG] Followers changed ({_lenses.Count} lens(es)): {(fsum.Length == 0 ? "none" : fsum)}");
        }
        if (_inventoryLogs < 2)
        {
            _inventoryLogs++;
            Plugin.Logger.LogInfo($"[NVG] Immersive inventory ({_lenses.Count} lens(es)): {string.Join(" | ", lines)}");
        }
        // The tubes' full material properties
        try { LogLensImage(); } catch { }
    }

    // Menus.NvgShaderOverrides: named float overrides on the tube materials (empty = the game's values)
    private void ApplyOverrides()
    {
        var spec = Plugin.NvgShaderOverrides.Value;
        if (string.IsNullOrEmpty(spec) || _lenses.Count == 0)
            return;
        foreach (var (t, _) in _lenses)
        {
            var r = t != null ? t.GetComponent<Renderer>() : null;
            var m = r != null ? r.sharedMaterial : null;
            if (m == null)
                continue;
            foreach (var pair in spec.Split(';'))
            {
                var eq = pair.IndexOf('=');
                if (eq <= 0)
                    continue;
                var name = pair.Substring(0, eq).Trim();
                if (!float.TryParse(pair.Substring(eq + 1).Trim(), out var v))
                    continue;
                try { if (m.HasProperty(name)) m.SetFloat(name, v); } catch { }
            }
        }
    }

    // ---- Immersive mount: the goggles are worn like real NODs. Instead of hand-tuning where they sit,
    // the mount pose is SOLVED from geometry each time they come on: the outer lens centres are fitted
    // onto the eye points (head position +/- IPD/2 along the head's right axis). A two-point rigid fit
    // (translation + rotation + uniform scale) is exact for those anchors, so there is nothing to tune.
    private GameObject _mount, _flipGo;
    private Transform _mounted, _mountOrigParent;
    private Vector3 _mountOrigPos, _mountOrigScale;
    private Quaternion _mountOrigRot;
    private float _flip = 1f;
    private float _gogglesOffAt = -1f;
    private int _mounts, _unmounts, _mountsLogged;
    private float _onAt;
    private Camera _mountCam;

    private void UpdateMount()
    {
        if (_mount == null)
            return;
        var cam = Camera.main;
        if (cam == null)
            return;
        // A new scene brings a new camera: remount there instead of keeping the old mount
        if (_mountCam != null && _mountCam.Pointer != cam.Pointer)
        {
            Plugin.Logger.LogInfo("[NVG] The camera changed (scene load): re-mounting");
            UnmountGoggles();
            _nextInventory = 0f;
            return;
        }
        _mountCam = cam;
        if (_mount.transform.parent != cam.transform)
            _mount.transform.SetParent(cam.transform, false);
        // Physically the device is rigid on the head: only the user's scale setting is applied here
        _mount.transform.localScale = Vector3.one * Mathf.Clamp(Plugin.NvgScale.Value, 0.1f, 10f);
        // The game re-enables its other variants: keep them off (cheap, no scene search)
        ReassertSuppressed();
        _flip = Mathf.MoveTowards(_flip, 0f, Time.unscaledDeltaTime * (Plugin.NvgFlipDown.Value ? 4f : 100f));
        if (_flipGo != null)
            _flipGo.transform.localRotation = Quaternion.Euler(-70f * _flip, 0f, 0f);
    }

    // Only one NVG implementation is ever presented: the parallel roots the game keeps around are
    // suppressed while the selected one is worn (renderers off, canvases disabled), restored on unmount.
    private readonly List<Transform> _supRoots = new();
    private readonly Restore _supRestore = new();

    private void SuppressOthers(Transform keep)
    {
        if (keep == null)
            return;
        var added = 0;
        foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Transform>(), FindObjectsSortMode.None))
        {
            var t = o.TryCast<Transform>();
            if (t == null || t.name != "NVGs" || !t.gameObject.activeInHierarchy || t.Pointer == keep.Pointer)
                continue;
            if (_mount != null && t.IsChildOf(_mount.transform))
                continue;
            var known = false;
            foreach (var k in _supRoots)
                if (k != null && k.Pointer == t.Pointer)
                    known = true;
            if (!known)
                _supRoots.Add(t);
            foreach (var r in t.GetComponentsInChildren<Renderer>(false))
                if (r != null && !r.forceRenderingOff)
                {
                    r.forceRenderingOff = true;
                    var rr = r;
                    _supRestore.Add(() => { if (rr != null) rr.forceRenderingOff = false; });
                    added++;
                }
            foreach (var cv in t.GetComponentsInChildren<Canvas>(true))
            {
                if (cv == null || !cv.enabled)
                    continue;
                cv.enabled = false;
                var cc = cv;
                _supRestore.Add(() => { if (cc != null) cc.enabled = true; });
            }
        }
        if (added > 0)
            Plugin.Logger.LogInfo($"[NVG] Suppressed {added} renderer(s) of the other NVG variant(s) while '{keep.name}' is worn");
    }

    // The game switches its variants back on; keep them off while the selected one is worn
    private void ReassertSuppressed()
    {
        foreach (var t in _supRoots)
        {
            if (t == null)
                continue;
            foreach (var r in t.GetComponentsInChildren<Renderer>(false))
                if (r != null && !r.forceRenderingOff)
                {
                    r.forceRenderingOff = true;
                    var rr2 = r;
                    _supRestore.Add(() => { if (rr2 != null) rr2.forceRenderingOff = false; });
                }
            foreach (var cv in t.GetComponentsInChildren<Canvas>(true))
                if (cv != null && cv.enabled)
                {
                    cv.enabled = false;
                    var cc2 = cv;
                    _supRestore.Add(() => { if (cc2 != null) cc2.enabled = true; });
                }
        }
    }

    private void RestoreSuppressed()
    {
        _supRestore.Release();
        _supRoots.Clear();
    }

    private void CacheRoots()
    {
        if (Time.unscaledTime < _nextRootCache)
            return;
        _nextRootCache = Time.unscaledTime + 5f;
        _knownRoots.Clear();
        foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Transform>(), FindObjectsSortMode.None))
        {
            var t = o.TryCast<Transform>();
            if (t == null || t.name != "NVGs")
                continue;
            if (_mount != null && t.IsChildOf(_mount.transform))
                continue;
            _knownRoots.Add(t);
            if (_knownRoots.Count >= 32)
                break;
        }
    }

    private Transform NearestKnownRoot()
    {
        var cam = Camera.main;
        Transform best = null;
        var bestD = float.MaxValue;
        foreach (var t in _knownRoots)
        {
            if (t == null)
                continue;
            var d = cam != null ? Vector3.Distance(cam.transform.position, t.position) : 0f;
            if (d < bestD)
            {
                bestD = d;
                best = t;
            }
        }
        return best;
    }

    // Rendering.NvgStencilPass = false: switch the NVG lens stencil pass off while worn (diagnostic for
    // whether the IR layer - laser, reticles, ECOTI - appears without the aperture mask), restored after
    private readonly Restore _stencilRestore = new();
    private bool _stencilHandled;

    private void SetStencil()
    {
        if (Plugin.NvgStencilPass.Value || _stencilHandled)
            return;
        _stencilHandled = true;
        try
        {
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UnityEngine.Rendering.HighDefinition.CustomPassVolume>(), FindObjectsSortMode.None))
            {
                var v = o.TryCast<UnityEngine.Rendering.HighDefinition.CustomPassVolume>();
                if (v == null || v.customPasses == null)
                    continue;
                foreach (var p in v.customPasses)
                {
                    var st = p != null ? p.TryCast<NvgLensStencilCustomPass>() : null;
                    if (st == null)
                        continue;
                    var was = st.enabled;
                    st.enabled = false;
                    _stencilRestore.Add(() => { if (st != null) st.enabled = was; });
                }
            }
            Plugin.Logger.LogInfo("[NVG] Lens stencil pass off (Rendering.NvgStencilPass)");
        }
        catch (Exception e) { Plugin.Logger.LogError($"[NVG] stencil: {e.GetType().Name}: {e.Message}"); }
    }

    // The NVG reticle renderers share layer 16 with the IR objects, so that layer can't simply be added to
    // the camera (it made the IR laser naked-eye visible). Only the reticles go onto the on-top layer, the
    // same way the original author handled them; everything is handed back on unmount.
    private readonly Dictionary<IntPtr, GameObject> _reticlesUp = new();

    private void ReticlesOnTop()
    {
        if (MenusOnTop.Layer < 0 || _me == null || _me.activeWeapon == null)
            return;
        var weapon = _me.activeWeapon.transform;
        List<IntPtr> away = null;
        foreach (var kv in _reticlesUp)
            if (kv.Value == null || !kv.Value.transform.IsChildOf(weapon))
                (away ??= new List<IntPtr>()).Add(kv.Key);
        if (away != null)
            foreach (var p in away)
            {
                try { if (_reticlesUp[p] != null) MenusOnTop.Release(_reticlesUp[p]); } catch { }
                _reticlesUp.Remove(p);
            }
        foreach (var h in _me.activeWeapon.GetComponentsInChildren<HWSReticleBrightness>(false))
        {
            var r = h != null ? h.ReticleRendererNVG : null;
            if (r == null || _reticlesUp.ContainsKey(r.gameObject.Pointer))
                continue;
            MenusOnTop.Put(r.gameObject);
            _reticlesUp[r.gameObject.Pointer] = r.gameObject;
        }
    }

    private void ReticlesBack()
    {
        foreach (var go in _reticlesUp.Values)
            try { if (go != null) MenusOnTop.Release(go); } catch { }
        _reticlesUp.Clear();
    }

    private void MountGoggles(Transform root)
    {
        if (root == null || _mount != null)
            return;
        var cam = Camera.main;
        if (cam == null)
            return;
        try
        {
            _mounted = root;
            _mountOrigParent = root.parent;
            _mountOrigPos = root.localPosition;
            _mountOrigRot = root.localRotation;
            _mountOrigScale = root.localScale;
            _mount = new GameObject("OperatorVR NVG Mount");
            UnityEngine.Object.DontDestroyOnLoad(_mount);
            _mount.transform.SetParent(cam.transform, false);
            _flipGo = new GameObject("OperatorVR NVG Flip");
            _flipGo.transform.SetParent(_mount.transform, false);
            // The device is worn: its authored pose relative to the camera is the physical truth.
            // Nothing derived from the lenses, the aim or the arms may move it.
            root.SetParent(_flipGo.transform, false);
            root.localPosition = _mountOrigPos;
            root.localRotation = _mountOrigRot;
            root.localScale = _mountOrigScale;
// Followers left enabled; game drives lens renderers\n// Head-lock and scale apply only to the cosmetic housing (the mount), not functional lens geometry
            _flip = 1f;
            _mounts++;
            Plugin.Logger.LogInfo($"[NVG] Goggles mounted on the head, mount #{_mounts} (was under '{(_mountOrigParent != null ? _mountOrigParent.name : "-")}')");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[NVG] mount: {e.GetType().Name}: {e.Message}");
            UnmountGoggles();
        }
    }

    // The game keeps writing the goggles' transform from its aim; hold them to the VR reference after
    // the game has updated, so the housing can never move relative to the head
    private void LateUpdate()
    {
        if (_mount == null || _mounted == null)
            return;
        try
        {
            var t = _mounted;
            if (Vector3.Distance(t.localPosition, _mountOrigPos) > 1e-4f)
                t.localPosition = _mountOrigPos;
            if (Quaternion.Angle(t.localRotation, _mountOrigRot) > 0.05f)
                t.localRotation = _mountOrigRot;
            if (Vector3.Distance(t.localScale, _mountOrigScale) > 1e-5f)
                t.localScale = _mountOrigScale;
        }
        catch { }
    }

    private void UnmountGoggles()
    {
        if (_mount == null)
            return;
        try
        {
            if (_mounted != null && _mountOrigParent != null)
            {
                _mounted.SetParent(_mountOrigParent, false);
                _mounted.localPosition = _mountOrigPos;
                _mounted.localRotation = _mountOrigRot;
                _mounted.localScale = _mountOrigScale;
            }
        }
        catch { }
        RestoreSuppressed();
        _stencilRestore.Release();
        _stencilHandled = false;
        UnityEngine.Object.Destroy(_mount);
        _mount = null;
        _flipGo = null;
        _mounted = null;
        _mountOrigParent = null;
        _flip = 1f;
        _unmounts++;
        ThawFollowers();
        ReticlesBack();
        Plugin.Logger.LogInfo($"[NVG] Goggles back on the game's own mount (unmount #{_unmounts})");
    }

    // The game animates the lenses as you aim. The followers are switched off while the goggles are worn
    // (this is the iteration where the fill and tracking were right), and restored on unmount.
    private readonly List<(NvgLensFollower f, bool was)> _frozenFollowers = new();

    private void FreezeFollowers(Transform root)
    {
        if (root == null)
            return;
        foreach (var f in root.GetComponentsInChildren<NvgLensFollower>(true))
        {
            if (f == null || !f.enabled)
                continue;
            _frozenFollowers.Add((f, true));
            f.enabled = false;
        }
        if (_frozenFollowers.Count > 0)
            Plugin.Logger.LogInfo($"[NVG] Froze {_frozenFollowers.Count} lens follower(s) while mounted");
    }

    private void ThawFollowers()
    {
        foreach (var (f, was) in _frozenFollowers)
            try { if (f != null) f.enabled = was; } catch { }
        _frozenFollowers.Clear();
    }
    // One probe for the NVG pipeline: the static lens registry the followers publish (the passes read it) and the
    // view gate that decides whether the NVG passes run at all. It answers "why is the IR image missing" with live
    // values instead of guesses - e.g. whether disabling the followers emptied the registry. Logged on change, capped.
    private float _nextRegistry;
    private int _registryLogs;
    private string _lastRegistry;

    private void ProbeRegistry()
    {
        if (Time.unscaledTime < _nextRegistry || _registryLogs >= 40)
            return;
        _nextRegistry = Time.unscaledTime + 5f;
        try
        {
            var lensRenderers = NvgLensFollower.ActiveLensRenderers;
            var worldCenters = NvgLensFollower.LensWorldCenters;
            var driver = NvgLensFollower.s_driver;
            var sb = new System.Text.StringBuilder();
            sb.Append($"[NVG] Registry: driver='{(driver != null ? driver.name : "none")}' active={NvgLensFollower.HasActiveLenses} " +
                      $"count={NvgLensFollower.LensCount} radius={NvgLensFollower.LensRadiusMeters:0.000} " +
                      $"lensRenderers={(lensRenderers == null ? "null" : lensRenderers.Length.ToString())} " +
                      $"worldCenters={(worldCenters == null ? "null" : worldCenters.Length.ToString())} " +
                      $"helmetCount={NvgLensFollower.s_helmetCount} activeCount={NvgLensFollower.s_activeCount}");
            var gates = 0;
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<NvgViewGate>(), FindObjectsSortMode.None))
            {
                var g = o.TryCast<NvgViewGate>();
                if (g == null || gates++ >= 3)
                    continue;
                var eyepiece = g.eyepieceCamera;
                var brain = g.brain;
                var active = brain != null ? brain.ActiveVirtualCamera : null;
                var eCam = eyepiece != null ? eyepiece.GetComponent<Camera>() : null;
                sb.Append($" | gate '{g.name}' eyepiece='{(eyepiece != null ? eyepiece.name : "-")}' " +
                          $"eyepieceActive={(eyepiece != null && eyepiece.isActiveAndEnabled)} " +
                          $"eyepieceCam={(eCam == null ? "-" : eCam.enabled ? "enabled" : "disabled")} " +
                          $"brainCam='{(g.brainCamera != null ? g.brainCamera.name : "-")}' " +
                          $"eyepieceParent='{(g.eyepieceParent != null ? g.eyepieceParent.name : "-")}' " +
                          $"activeVCam='{(active != null ? active.Name : "-")}'");
            }
            var line = sb.ToString();
            if (line != _lastRegistry)
            {
                _lastRegistry = line;
                _registryLogs++;
                Plugin.Logger.LogInfo(line);
            }
        }
        catch (Exception e)
        {
            if (_registryLogs++ < 3)
                Plugin.Logger.LogInfo($"[NVG] Registry probe failed: {e.GetType().Name}: {e.Message}");
        }
    }

    // What the hands were doing at the moment the goggles changed: names the accidental toggle
    private static string InputAtToggle()
    {
        try
        {
            var dr = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
            var dl = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
            var gr = dr.isValid && XRFeature.Float(dr.deviceId, "Grip", out var vr) ? vr : 0f;
            var gl = dl.isValid && XRFeature.Float(dl.deviceId, "Grip", out var vl) ? vl : 0f;
            var tr = dr.isValid && XRFeature.Float(dr.deviceId, "Trigger", out var vtr) ? vtr : 0f;
            var axis = dl.isValid && XRFeature.Vector2(dl.deviceId, "Primary2DAxis", out var va) ? va : Vector2.zero;
            return $" - grips R {gr:0.00} L {gl:0.00}, R trigger {tr:0.00}, L stick ({axis.x:0.00}, {axis.y:0.00}), touch={Plugin.TouchActive}";
        }
        catch { return ""; }
    }

    private bool GogglesOn()
    {
        if (_me == null)
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<PlayerNetworking>(), FindObjectsSortMode.None))
            {
                var p = o.TryCast<PlayerNetworking>();
                if (p != null && p.gameObject.name.Contains("MyPlayer"))
                {
                    _me = p;
                    break;
                }
            }
        return _me != null && _me.nvgsOn;
    }
}














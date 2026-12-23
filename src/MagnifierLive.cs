using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

namespace OperatorVR;

/// <summary>
/// Keeps a flipped-up magnifier's picture live (2026-11-04: "the camera froze again. The magnifier, can we sort it out?
/// And keep it sorted").
///
/// The game only draws a scope's camera while it thinks you aim down that sight. In VR you look through the magnifier
/// without that, so the lens kept the last picture, frozen. The log showed it plainly: 'Scope Camera' drew 1 picture a
/// frame while aiming and 0 the moment you stopped, with the magnifier still up. Re-setting the game's own switch
/// (ScopeInputSetter.camEnabled) wasn't enough: that switch stayed on while the camera still didn't draw.
///
/// So this checks what actually happens: it counts the scope camera's renders (RenderPipelineManager), and while the
/// magnifier is up on the gun in hand and the camera hasn't drawn for a few frames, it first asks the game to run it
/// (cams on, effect on, camera on) and, if it still doesn't draw, draws it itself each frame. As soon as the game draws
/// it again (you aim), or the magnifier is flipped down, it stops. Rendering.KeepMagnifierLive.
/// </summary>
public class MagnifierLive : MonoBehaviour
{
    public MagnifierLive(IntPtr ptr) : base(ptr) { }

    // Frames without a render before stepping in: short enough not to see it stop, long enough to skip the scope's own
    // render interval
    private const int StallFrames = 3;

    private static readonly Dictionary<IntPtr, int> s_lastDrawn = new();
    private static bool s_ourRender, s_hooked;

    private readonly List<FlipSightBehavior> _flips = new();
    private float _nextFind;
    private bool _drawing;          // drawing the magnifier ourselves
    private int _nudges, _logs, _drawnByUs, _stalls;
    private float _reportAt;

    private static void Hook()
    {
        if (s_hooked)
            return;
        s_hooked = true;
        try
        {
            RenderPipelineManager.add_beginCameraRendering(
                DelegateSupport.ConvertDelegate<Il2CppSystem.Action<ScriptableRenderContext, Camera>>(
                    new Action<ScriptableRenderContext, Camera>((_, c) =>
                    {
                        if (c != null && !s_ourRender)
                            s_lastDrawn[c.Pointer] = Time.frameCount;
                    })));
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Magnifier] counting renders: {e.GetType().Name}: {e.Message}");
        }
    }

    private void LateUpdate()
    {
        using var __t = ModTime.Measure("MagnifierLive");
        if (!OpenXRBootstrap.IsRunning || !(Plugin.KeepMagnifierLive.Value || Plugin.ScopesAlwaysLive.Value))
        {
            _drawing = false;
            if (_darkLenses.Count > 0)
                AllLensesBack();
            return;
        }
        try
        {
            Hook();
            if (Time.unscaledTime >= _nextFind)
            {
                _nextFind = Time.unscaledTime + 1f;
                FindMagnifiers();
            }
            // Always live, flipped up or down: a lens does not stop being a lens (the owner's rule).
            var any = false;
            foreach (var f in _flips)
                if (f != null && f.gameObject.activeInHierarchy)
                {
                    any = true;
                    Keep(f);
                }
            if (!any && _drawing)
                Stop("magnifier put away");
            foreach (var sc in _gunScopes)
                if (sc != null)
                    KeepScope(sc);
            foreach (var r in _realScopes)
                if (r != null)
                    KeepRealScope(r);
            Report();
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Magnifier] {e.GetType().Name}: {e.Message}");
            _nextFind = Time.unscaledTime + 5f;
        }
    }

    private void FindMagnifiers()
    {
        _flips.Clear();
        // Under the player only (was a whole-level search every second)
        var me = LocalPlayer.Get();
        if (me != null)
            foreach (var f in me.GetComponentsInChildren<FlipSightBehavior>(false))
                if (f != null)
                    _flips.Add(f);
        FindGunScopes();
    }

    // ---- Fixed scopes (ACOG, Elcan...) on the gun in hand ----
    // 2026-11-05: "the ACOG is all right aiming close to my face, but aimed down, away from my face, it was a still
    // picture". Same cause as the magnifier: the game draws a scope's camera only while you're aimed in ('Scope Camera'
    // +0 renders in the 10 s windows between aims). In VR you see the lens from the hip too, so while it isn't aimed
    // the picture is drawn here, every Rendering.ScopeAsideFrames frames to keep the cost down (each draw is a
    // whole extra view of the scene)
    private readonly List<UltimateScopes.ScopeController> _gunScopes = new();
    private readonly Dictionary<IntPtr, int> _scopeOurFrame = new();
    private readonly HashSet<IntPtr> _scopeDrawing = new();
    private PlayerNetworking _me;

    // Lenses blacked out while not aimed, with their own materials, so they can be put back (aimed in, weapon changed,
    // VR stopped). Switching the lens off showed the world through the empty scope tube instead of black ("I don't
    // think it went dark"); the user then asked for it black when down (2026-11-05): the lens gets a plain black
    // material instead, so it still costs nothing
    private readonly Dictionary<IntPtr, (Renderer lens, Material[] own)> _darkLenses = new();
    private Material _black;
    private bool _blackLogged;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private Material Black(UltimateScopes.ScopeController sc) => Black(sc.transform, sc.LensRenderer);

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private Material Black(Transform scope, Renderer lensRenderer)
    {
        if (_black != null)
            return _black;
        // HDRP's unlit shader if the game shipped it; otherwise a copy of one of the scope's own (lit) materials with
        // its colour black and its texture removed
        var unlit = Shader.Find("HDRP/Unlit");
        if (unlit != null)
        {
            _black = new Material(unlit) { name = "OperatorVR black lens" };
            _black.SetColor("_UnlitColor", Color.black);
        }
        else
        {
            var root = scope.parent != null ? scope.parent : scope;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.Pointer == lensRenderer?.Pointer || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_BaseColor"))
                    continue;
                _black = new Material(r.sharedMaterial) { name = "OperatorVR black lens" };
                _black.SetColor("_BaseColor", Color.black);
                if (_black.HasProperty("_BaseColorMap")) _black.SetTexture("_BaseColorMap", null);
                if (_black.HasProperty("_Smoothness")) _black.SetFloat("_Smoothness", 0.3f);
                if (_black.HasProperty("_EmissiveColor")) _black.SetColor("_EmissiveColor", Color.black);
                break;
            }
        }
        if (!_blackLogged)
        {
            _blackLogged = true;
            Plugin.Logger.LogInfo(_black == null ? "[Scope] No material found to black out the lens: switching it off instead"
                : $"[Scope] Lens black-out material made from {(unlit != null ? "HDRP/Unlit" : $"shader '{_black.shader.name}'")}");
        }
        return _black;
    }

    /// <summary>Shows the scope's picture, or blacks the lens out; true if that changed anything.</summary>
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private bool LensOn(UltimateScopes.ScopeController sc, bool on) => LensOn(sc.LensRenderer, sc.transform, on);

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private bool LensOn(Renderer lens, Transform scope, bool on)
    {
        if (lens == null)
            return false;
        var dark = _darkLenses.TryGetValue(lens.Pointer, out var entry);
        if (!on && dark && _black != null && lens.sharedMaterial != null && lens.sharedMaterial.Pointer != _black.Pointer)
        {
            // The game put its own material back while we had it black: black again (its own is kept from before)
            var again = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Material>(entry.own.Length);
            for (var i = 0; i < entry.own.Length; i++)
                again[i] = _black;
            lens.sharedMaterials = again;
            return false;
        }
        if (on == !dark)
            return false;
        if (on)
        {
            Restore(entry);
            _darkLenses.Remove(lens.Pointer);
            return true;
        }
        var own = lens.sharedMaterials;
        var black = Black(scope, lens);
        if (black == null)
            lens.forceRenderingOff = true;
        else
        {
            var mats = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Material>(own.Length);
            for (var i = 0; i < own.Length; i++)
                mats[i] = black;
            lens.sharedMaterials = mats;
        }
        var copy = new Material[own.Length];
        for (var i = 0; i < own.Length; i++)
            copy[i] = own[i];
        _darkLenses[lens.Pointer] = (lens, copy);
        return true;
    }

    private static void Restore((Renderer lens, Material[] own) entry)
    {
        if (entry.lens == null)
            return;
        entry.lens.forceRenderingOff = false;
        var mats = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Material>(entry.own.Length);
        for (var i = 0; i < entry.own.Length; i++)
            mats[i] = entry.own[i];
        entry.lens.sharedMaterials = mats;
    }

    private void AllLensesBack()
    {
        foreach (var e in _darkLenses.Values)
            try { Restore(e); } catch { }
        _darkLenses.Clear();
    }

    private void FindGunScopes()
    {
        _gunScopes.Clear();
        _realScopes.Clear();
        try { FindGunScopesInHand(); }
        finally
        {
            // A scope left dark on a gun that was put away comes back on
            var keep = new HashSet<IntPtr>();
            foreach (var sc in _gunScopes)
                if (sc != null && sc.LensRenderer != null)
                    keep.Add(sc.LensRenderer.Pointer);
            foreach (var r in _realScopes)
            {
                Renderer mr = null;
                try { mr = r != null ? r._mr : null; } catch { }
                if (mr != null)
                    keep.Add(mr.Pointer);
            }
            // ...and the magnifiers on the player, whose lens is blacked out by Keep while not aimed
            foreach (var f in _flips)
            {
                var msc = f != null ? f.GetComponentInChildren<UltimateScopes.ScopeController>(true) : null;
                if (msc != null && msc.LensRenderer != null)
                    keep.Add(msc.LensRenderer.Pointer);
            }
            var back = new List<IntPtr>();
            foreach (var kv in _darkLenses)
                if (!keep.Contains(kv.Key))
                    back.Add(kv.Key);
            foreach (var p in back)
            {
                try { Restore(_darkLenses[p]); } catch { }
                _darkLenses.Remove(p);
            }
        }
    }

    private void FindGunScopesInHand()
    {
        _me = LocalPlayer.Get();
        var gun = _me != null ? _me.activeWeapon : null;
        if (gun == null)
            return;
        foreach (var sc in gun.GetComponentsInChildren<UltimateScopes.ScopeController>(false))
            if (sc != null && sc.GetComponentInParent<FlipSightBehavior>() == null)   // magnifiers are handled above
                _gunScopes.Add(sc);
        foreach (var r in gun.GetComponentsInChildren<RealisticScopeEffectV2>(false))
            if (r != null && r.GetComponentInParent<FlipSightBehavior>() == null &&
                r.GetComponentInChildren<UltimateScopes.ScopeController>(true) == null &&
                r.GetComponentInParent<UltimateScopes.ScopeController>() == null)   // those are handled as the ACOG kind
                _realScopes.Add(r);
    }

    // ---- The game's other scope kind (RealisticScopeEffectV2) ----
    // "Shall we make it for all scopes that until you put it to your eye they're all black?" (2026-11-06). The ACOG
    // kind (UltimateScopes) and the flip-up magnifier already were; scopes of this kind draw onto their lens (_mr) the
    // same way. Not aimed (the game's isADS), the lens is black; aimed, the game's own picture. Rendering.ScopeAsideFrames 0
    private readonly List<RealisticScopeEffectV2> _realScopes = new();

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void KeepRealScope(RealisticScopeEffectV2 r)
    {
        Renderer lens = null;
        try { lens = r._mr; } catch { }
        if (lens == null || !r.gameObject.activeInHierarchy)
            return;
        // Always live: a piece of glass does not turn off when flipped or when not aimed
        if (LensOn(lens, r.transform, true) && _logs++ < 40)
            Plugin.Logger.LogInfo($"[Scope] '{r.name}' lens forced live (always-on behavior)");
        return;
    }

    // Settled: the scope's camera turning slower than SettleSpeed degrees a second for SettleTime. Once shown it stays
    // shown for the rest of that aim (normal aiming about doesn't blank it), and it's shown after SettleGiveUp anyway
    // (13:50 play: the turning test said "settled" 0.06 s into every aim, yet the slice was still there: the camera
    // isn't turning in the world. It's a "Dual Render" scope, which may move or re-aim its camera inside the scope as
    // the gun comes to the eye. So now the camera must also be still relative to the scope itself, and the first 0.8 s
    // of the first aims are logged: where the camera sits in the scope, which way it looks, its field of view)
    private const float SettleSpeed = 20f, SettleMove = 0.03f, SettleTime = 0.08f, SettleGiveUp = 0.9f;
    private readonly Dictionary<IntPtr, (int frame, float start, Vector3 fwd, Vector3 lpos, Vector3 lfwd, float calm, bool shown, float nextLog)> _settle = new();
    private int _settleLogs;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private bool Settled(UltimateScopes.ScopeController sc, Camera cam)
    {
        var key = cam.Pointer;
        var fwd = cam.transform.forward;
        var st = sc.transform;
        var lpos = st.InverseTransformPoint(cam.transform.position);
        var lfwd = st.InverseTransformDirection(fwd);
        var fresh = !_settle.TryGetValue(key, out var s) || Time.frameCount - s.frame > StallFrames + 2;
        if (fresh)
        {
            s = (Time.frameCount, Time.unscaledTime, fwd, lpos, lfwd, 0f, false, Time.unscaledTime);   // a new aim
            _settleLogs++;
        }
        var since = Time.unscaledTime - s.start;
        if (_settleLogs <= 6 && since <= 0.8f && Time.unscaledTime >= s.nextLog)
        {
            s.nextLog = Time.unscaledTime + 0.1f;
            Plugin.Logger.LogInfo($"[Scope] aim {_settleLogs} at {since:0.00} s: camera in the scope at ({lpos.x * 100f:0.0}, {lpos.y * 100f:0.0}, {lpos.z * 100f:0.0}) cm looking ({lfwd.x:0.000}, {lfwd.y:0.000}, {lfwd.z:0.000}), fov {cam.fieldOfView:0.0}, near {cam.nearClipPlane:0.000}, lens shown {s.shown}");
        }
        if (!s.shown)
        {
            var dt = Mathf.Max(1e-4f, Time.unscaledDeltaTime);
            var speed = Mathf.Max(Vector3.Angle(s.fwd, fwd), Vector3.Angle(s.lfwd, lfwd)) / dt;
            var move = Vector3.Distance(s.lpos, lpos) * st.lossyScale.x / dt;
            s.calm = speed < SettleSpeed && move < SettleMove ? s.calm + dt : 0f;
            var aimedFor = Time.unscaledTime - s.start;
            if (s.calm >= SettleTime || aimedFor >= SettleGiveUp)
            {
                s.shown = true;
                if (_logs++ < 60)
                    Plugin.Logger.LogInfo($"[Scope] '{cam.name}' picture shown {aimedFor:0.00} s into the aim ({(aimedFor >= SettleGiveUp ? "still turning, shown anyway" : "settled")})");
            }
        }
        s.frame = Time.frameCount;
        s.fwd = fwd;
        s.lpos = lpos;
        s.lfwd = lfwd;
        _settle[key] = s;
        return s.shown;
    }

    // The old ScopeNear plane was removed (2026-12-23, the owner: "if the gun is in the way the gun is
    // in the way" - no arbitrary plane "just in case"). It was also dead code: NearClip had no caller.
    private readonly Dictionary<IntPtr, bool> _lastUp = new();
    private readonly HashSet<IntPtr> _reticleLogged = new();

    // One-shot evidence for the missing collimator reticle inside the magnifier: the scope camera's
    // mask and every reticle-like renderer's layer / whether the mask includes it.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void LogReticleInfo(UltimateScopes.ScopeController sc, Camera cam)
    {
        if (!_reticleLogged.Add(cam.Pointer))
            return;
        try
        {
            var mask = cam.cullingMask;
            Plugin.Logger.LogInfo($"[Reticle] scope camera '{cam.name}' mask=0x{mask:X} near={cam.nearClipPlane:0.000} " +
                                  $"target={(cam.targetTexture != null ? cam.targetTexture.name : "-")}");

            Renderer ret = null;
            var t = sc.GetType();
            var prop = t.GetProperty("ReticleRenderer");
            if (prop != null) ret = prop.GetValue(sc) as Renderer;
            if (ret == null)
            {
                var field = t.GetField("ReticleRenderer");
                if (field != null) ret = field.GetValue(sc) as Renderer;
            }
            if (ret != null)
                Plugin.Logger.LogInfo($"[Reticle] ScopeController.ReticleRenderer '{ret.name}' layer={ret.gameObject.layer} " +
                                      $"inMask={((mask & (1 << ret.gameObject.layer)) != 0)} enabled={ret.enabled} " +
                                      $"shader={(ret.sharedMaterial != null ? ret.sharedMaterial.shader.name : "-")}");

            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), FindObjectsSortMode.None))
            {
                var r = o.TryCast<Renderer>();
                if (r == null) continue;
                var n = r.name.ToLowerInvariant();
                if (!n.Contains("reticle") && !n.Contains("sight picture"))
                    continue;
                Plugin.Logger.LogInfo($"[Reticle] renderer '{r.name}' layer={r.gameObject.layer} " +
                                      $"inScopeMask={((mask & (1 << r.gameObject.layer)) != 0)} enabled={r.enabled} active={r.gameObject.activeInHierarchy}");
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"[Reticle] probe: {e.GetType().Name}: {e.Message}");
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void KeepScope(UltimateScopes.ScopeController sc)
    {
        var cam = sc.DualRenderCamera;
        if (cam == null || cam.targetTexture == null || !sc.gameObject.activeInHierarchy)
            return;
        // Always live: a piece of glass does not turn off when flipped or when not aimed
        if (LensOn(sc, true) && _logs++ < 40)
            Plugin.Logger.LogInfo($"[Scope] '{sc.name}' lens forced live (always-on behavior)");
        // Re-enable the camera if the game switched it off with the optic equipped, and keep the
        // lens pointed at the camera's current texture (Watch was dead code: a re-equipped optic
        // kept showing its old texture until ADS).
        if (!cam.enabled)
        {
            cam.enabled = true;
            if (_logs++ < 40)
                Plugin.Logger.LogInfo($"[Scope] '{sc.name}' scope camera re-enabled (was off while equipped)");
        }
        Watch(sc, cam);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Keep(FlipSightBehavior f)
    {
        var sc = f.GetComponentInChildren<UltimateScopes.ScopeController>(true);
        var cam = sc != null ? sc.DualRenderCamera : null;
        if (cam == null || cam.targetTexture == null)
            return;

        // Always live: a piece of glass does not turn off when flipped or when not aimed
        if (LensOn(sc, true) && _logs++ < 40)
            Plugin.Logger.LogInfo($"[Magnifier] '{f.name}' lens forced live (always-on behavior)");
        if (!cam.enabled)
        {
            cam.enabled = true;
            if (_logs++ < 40)
                Plugin.Logger.LogInfo($"[Magnifier] '{f.name}' scope camera re-enabled (was off while equipped)");
        }
        LogReticleInfo(sc, cam);
        var up = f.TargetIndex != f.StowedIndex;
        if (!_lastUp.TryGetValue(f.Pointer, out var wasUp) || wasUp != up)
        {
            _lastUp[f.Pointer] = up;
            Plugin.Logger.LogInfo($"[Magnifier] '{f.name}' flipped {(up ? "up" : "down")}: cam '{cam.name}' enabled={cam.enabled} " +
                                  $"target={(cam.targetTexture != null ? cam.targetTexture.name : "-")} lensEnabled={(sc.LensRenderer != null && sc.LensRenderer.enabled)}");
        }
        Watch(sc, cam);
    }

    // 2026-11-05, 90 Hz run: "as I turned my head it was still the same picture; moving more to the right it came
    // unstuck", while the log showed 'Scope Camera' drawing every frame. So the picture was made but either the camera
    // wasn't turning with the gun, or the lens showed another texture than the one drawn into. Checked every 10 frames
    // while the magnifier is up: the lens is pointed back at the camera's texture if it isn't, and moments where the
    // view turns but the scope camera doesn't are logged
    private int _watchFrame, _watchLogs, _texFixes;
    private Quaternion _lastCamRot, _lastViewRot;
    private bool _haveWatch;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Watch(UltimateScopes.ScopeController sc, Camera cam)
    {
        if (Time.frameCount - _watchFrame < 10)
            return;
        _watchFrame = Time.frameCount;

        // 1. The lens shows the texture the camera draws into
        var target = cam.targetTexture;
        if (sc.LensRenderer != null)
            foreach (var m in sc.LensRenderer.sharedMaterials)
                PointLensAt(m, target, sc.name);
        PointLensAt(sc._scopeMaterial, target, sc.name);

        // 2. The scope camera turns when the view (head + gun) turns
        var view = Camera.main;
        if (view == null)
            return;
        var camRot = cam.transform.rotation;
        var viewRot = view.transform.rotation;
        if (_haveWatch)
        {
            var camTurn = Quaternion.Angle(_lastCamRot, camRot);
            var viewTurn = Quaternion.Angle(_lastViewRot, viewRot);
            if (viewTurn > 3f && camTurn < 0.3f && _watchLogs++ < 30)
            {
                var gun = sc.transform;
                Plugin.Logger.LogInfo($"[Magnifier] view turned {viewTurn:0.0}Â° in 10 frames but the scope camera only {camTurn:0.00}Â° " +
                                      $"(camera fwd {Fmt(cam.transform.forward)}, scope fwd {Fmt(gun.forward)}, view fwd {Fmt(view.transform.forward)}, " +
                                      $"camera under scope: {cam.transform.IsChildOf(gun)})");
            }
        }
        _lastCamRot = camRot;
        _lastViewRot = viewRot;
        _haveWatch = true;
    }

    private static string Fmt(Vector3 v) => $"({v.x:0.00},{v.y:0.00},{v.z:0.00})";

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void PointLensAt(Material m, RenderTexture target, string scope)
    {
        if (m == null || target == null)
            return;
        foreach (var prop in m.GetTexturePropertyNames())
        {
            var tex = m.GetTexture(prop);
            if (tex == null || tex.Pointer == target.Pointer)
                continue;
            var rt = tex.TryCast<RenderTexture>();
            // Only another render texture of the scope's own kind (square, 2D): never the lens's regular textures
            if (rt == null || rt.width != rt.height || rt.dimension != UnityEngine.Rendering.TextureDimension.Tex2D)
                continue;
            m.SetTexture(prop, target);
            if (_texFixes++ < 20)
                Plugin.Logger.LogInfo($"[Magnifier] '{scope}' lens material '{m.name}' showed '{rt.name}' {rt.width}x{rt.height} in {prop}, " +
                                      $"not the {target.width}x{target.height} the camera draws into: pointed it at the camera's");
        }
    }

    private void Stop(string why)
    {
        _drawing = false;
        if (_logs++ < 40)
            Plugin.Logger.LogInfo($"[Magnifier] Stopped drawing the magnifier myself: {why}");
    }

    // Every 30 s while it had to step in: how often, so the log shows it's working
    private void Report()
    {
        if (Time.unscaledTime < _reportAt)
            return;
        _reportAt = Time.unscaledTime + 30f;
        if (_drawnByUs == 0 && _stalls == 0)
            return;
        Plugin.Logger.LogInfo($"[Magnifier] Last 30 s: picture stopped {_stalls}x, drew it myself {_drawnByUs} frames");
        _drawnByUs = _stalls = 0;
    }
}


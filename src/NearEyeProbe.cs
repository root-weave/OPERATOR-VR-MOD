using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace OperatorVR;

/**
 * NearEyeProbe: one instrument per question (principle 15).
 * 
 * Names each visible renderer that comes within 0.6 m of the eye, once each,
 * with its name, shader, size and full path. The log records whatever meshes
 * appear there - hair, hat, scrim, geometry pop-in - without the user needing
 * to pre-configure anything. Always on when VR runs; capped at 60 unique entries.
 * 
 * Read-only: nothing is hidden, moved, or toggled. The probe merely reports.
 */
public class NearEyeProbe : MonoBehaviour
{
    public NearEyeProbe(IntPtr ptr) : base(ptr) { }

    private const float Reach = 0.6f;
    private float _next;
    private int _logs;
    private readonly HashSet<IntPtr> _seen = new();

    private void Update()
    {
        // Always on when VR runs - no config gate. The log records whatever appears.
        if (!OpenXRBootstrap.IsRunning)
            return;
        if (Time.unscaledTime < _next)
            return;
        _next = Time.unscaledTime + 10f;
        try
        {
            var cam = Camera.main;
            if (cam == null)
                return;
            var eye = cam.transform.position;
            using var __t = ModTime.Measure("NearEyeProbe");
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Renderer>(), FindObjectsSortMode.None))
            {
                if (_logs >= 60)
                    return;
                var r = o.TryCast<Renderer>();
                if (r == null || !r.enabled || !r.isVisible || _seen.Contains(r.Pointer))
                    continue;
                var b = r.bounds;
                var d = Vector3.Distance(eye, b.ClosestPoint(eye));
                if (d > Reach)
                    continue;
                _seen.Add(r.Pointer);
                _logs++;
                // Camera space is what matters: +z is in front of the eye, and anything nearer than the
                // near clip plane cannot be drawn. Bounds centre, so a big mesh can still contain the eye.
                var local = cam.transform.InverseTransformPoint(b.center);
                var inside = b.Contains(eye);
                Plugin.Logger.LogInfo($"[NearEye] visible mesh within {d:0.00} m of the eye: '{r.name}' " +
                                      $"shader '{(r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "-")}' " +
                                      $"size {b.size.x:0.00}x{b.size.y:0.00}x{b.size.z:0.00} " +
                                      $"camera-space ({local.x:+0.00;-0.00}, {local.y:+0.00;-0.00}, {local.z:+0.00;-0.00})" +
                                      $"{(inside ? " eye-inside-bounds" : "")} @ {LaptopDiagnostics.Path(r.transform)}");
            }
        }
        catch (Exception e)
        {
            if (_logs++ < 3)
                Plugin.Logger.LogError($"[NearEye] {e.GetType().Name}: {e.Message}");
        }
    }
}

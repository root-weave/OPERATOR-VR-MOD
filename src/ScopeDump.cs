using System;
using System.IO;
using BepInEx;
using UnityEngine;

namespace OperatorVR;

/// <summary>
/// Harness-only: saves the scope camera's render texture to PNG a few times while aiming, so a
/// visual artifact (geometric lines, stale image) can be inspected as an image instead of guessed.
/// Runs only with Diagnostics.HarnessDebug on, a few dumps per session.
/// </summary>
public class ScopeDump : MonoBehaviour
{
    public ScopeDump(IntPtr ptr) : base(ptr) { }

    private float _next;
    private int _count;
    private const int MaxDumps = 12;

    private void Update()
    {
        if (!Plugin.HarnessDebug.Value || Time.unscaledTime < _next || _count >= MaxDumps)
            return;
        _next = Time.unscaledTime + 3f;

        Camera cam = null;
        foreach (var c in Resources.FindObjectsOfTypeAll<Camera>())
        {
            if (c != null && c.name.Contains("Scope Camera") && c.targetTexture != null)
            {
                cam = c;
                break;
            }
        }
        if (cam == null)
            return;

        var rt = cam.targetTexture;
        try
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            var dir = Path.Combine(Paths.GameRootPath, "scope_dump");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"scope-{_count:00}-{rt.width}x{rt.height}.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Plugin.Logger.LogInfo($"[ScopeDump] saved {path} from '{cam.name}' rt '{rt.name}' {rt.width}x{rt.height} created={rt.IsCreated()}");
            _count++;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"[ScopeDump] failed: {e.GetType().Name}: {e.Message}");
            _count = MaxDumps;
        }
    }
}

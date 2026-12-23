using UnityEngine;
using UnityEngine.SceneManagement;
using UnframeVR.Core;

namespace OperatorVR;

/// <summary>
/// Low-overhead harness diagnostics: periodic [Harness] heartbeat lines for run-harness.ps1
/// and quick log triage. Enabled by Controls/Diagnostics config HarnessDebug.
/// </summary>
public class HarnessDebugProbe : MonoBehaviour
{
    public HarnessDebugProbe(System.IntPtr ptr) : base(ptr) { }

    private float _next;
    private float _fpsAccum;
    private int _fpsFrames;
    private float _lastFps;
    private string _lastScene = "";

    private void Update()
    {
        if (!Plugin.HarnessDebug.Value)
            return;

        _fpsAccum += Time.unscaledDeltaTime;
        _fpsFrames++;
        if (_fpsAccum >= 1f)
        {
            _lastFps = _fpsFrames / _fpsAccum;
            _fpsAccum = 0f;
            _fpsFrames = 0;
        }

        var scene = SceneManager.GetActiveScene().name ?? "";
        if (scene != _lastScene)
        {
            _lastScene = scene;
            Plugin.Logger.LogInfo($"[Harness] scene='{scene}'");
        }

        if (Time.unscaledTime < _next)
            return;
        _next = Time.unscaledTime + 5f;

        var vr = OpenXRBootstrap.IsRunning;
        var profile = ControlProfile.ProfileName;
        var touch = Plugin.TouchActive;
        var grip = LeftHand.Gripped;
        var canGrab = LeftHand.CanGrabFront;
        var physDpad = TouchKeys.PhysicalDpadDetected;
        var dpadMode = Plugin.PhysicalDpadMode.Value ?? "Auto";
        var frontGripToggle = ControlProfile.FrontGripToggle;
        Plugin.Logger.LogInfo(
            $"[Harness] hb vr={(vr ? 1 : 0)} scene='{scene}' profile={profile} touch={(touch ? 1 : 0)} " +
            $"dpadMode={dpadMode} physDpad={(physDpad ? 1 : 0)} grip={(grip ? 1 : 0)} canGrab={(canGrab ? 1 : 0)} " +
            $"frontGripToggle={(frontGripToggle ? 1 : 0)} fps={_lastFps:0.0}");
    }
}

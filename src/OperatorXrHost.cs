using UnityEngine;
using UnframeVR.Core;

namespace OperatorVR;

/// <summary>
/// OPERATOR's answer to <see cref="IXrHost"/>: reads the mod's config entries live and
/// exposes the local player the same way the rest of the mod does (through LocalPlayer).
/// This is the only place Core learns anything about OPERATOR.
/// </summary>
internal sealed class OperatorXrHost : IXrHost
{
    private static readonly string[] FrontEnd = { "ApplicationSplashScreen", "3d Menu" };

    public string[] FrontEndScenes => FrontEnd;
    public bool AutoStart => Plugin.AutoStart.Value;
    public float AutoStartDelay => Plugin.AutoStartDelay.Value;
    public bool PauseInMainMenu => Plugin.PauseInMainMenu.Value;
    public OpenXRNative.RenderMode RenderMode => Plugin.StereoRenderMode.Value;
    public OpenXRNative.DepthSubmissionMode DepthSubmission => Plugin.DepthSubmission.Value;
    public float RenderScale => Plugin.RenderScale.Value;
    public string Runtime => Plugin.Runtime.Value;
    public string ActionSetName => "operatorvr";
    public string ActionSetLocalizedName => "OperatorVR";

    public bool PositionalTracking => Plugin.PositionalTracking.Value;
    public bool UseGamePitch => Plugin.UseGamePitch.Value;
    public bool FixUpsideDown => Plugin.FixUpsideDown.Value;
    public string RecenterKey => Plugin.RecenterKey.Value;
    public bool RecenterOnLoad => Plugin.RecenterOnLoad.Value;
    public bool LockEyeWhenAiming => Plugin.LockEyeWhenAiming.Value;
    public bool TouchControls => Plugin.TouchControls.Value;
    public bool SteadyEyeHeight => Plugin.SteadyEyeHeight.Value;
    public bool Diagnostics => Plugin.Diagnostics.Value;

    private static PlayerNetworking Player => LocalPlayer.Get();

    public Transform PlayerRoot => Player != null ? Player.transform : null;
    public bool IsAimingDownSights
    {
        get
        {
            try { var p = Player; return p != null && p.isADS; } catch { return false; }
        }
    }

    public Transform ActiveWeaponParent
    {
        get
        {
            try { var p = Player; return p != null ? p.ActiveWeaponParent : null; } catch { return null; }
        }
    }

    public Transform ActiveWeapon
    {
        get
        {
            try
            {
                var p = Player;
                return p != null && p.activeWeapon != null ? p.activeWeapon.transform : null;
            }
            catch { return null; }
        }
    }

    public void RecenterAfter(int milliseconds, string why) => HeadTracking.RecenterAfter(milliseconds, why);}

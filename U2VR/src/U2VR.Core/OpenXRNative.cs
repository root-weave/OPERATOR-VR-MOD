using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace U2VR.Core;

/// <summary>
/// P/Invoke bindings into UnityOpenXR.dll (from com.unity.xr.openxr 1.19.0).
/// Signatures are copied from the package's OpenXRLoaderBase.cs / OpenXRFeatureInternal.cs /
/// OpenXRRenderSettings.cs, since the game ships none of the managed OpenXR code.
/// </summary>
public static class OpenXRNative
{
    private const string Lib = "UnityOpenXR";

    /// <summary>Where the game keeps Unity's native plugins. Set by the host before any XR call
    /// (e.g. &lt;game root&gt;\&lt;process&gt;_Data\Plugins\x86_64).</summary>
    public static string PluginDir = "";

    /// <summary>
    /// .NET only probes the mod's folder and the game root for DllImport, so point
    /// "UnityOpenXR" at the copy in Plugins\x86_64. If Unity already loaded it, this returns the same module.
    /// </summary>
    public static void RegisterResolver()
    {
        NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), Resolve);
    }

    // Named method rather than a lambda: the lambda form needs NullableAttribute, which this build lacks
    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (name != Lib)
            return IntPtr.Zero;
        if (string.IsNullOrEmpty(PluginDir))
        {
            Log.Error("[OpenXR] Native plugin folder not set by the host");
            return IntPtr.Zero;
        }
        var path = Path.Combine(PluginDir, Lib + ".dll");
        if (NativeLibrary.TryLoad(path, out var handle))
            return handle;
        Log.Error($"[OpenXR] Could not load {path}");
        return IntPtr.Zero;
    }

    /// <summary>Mirrors OpenXRFeature.NativeEvent; order matters.</summary>
    public enum NativeEvent
    {
        XrSetupConfigValues,
        XrSystemIdChanged,
        XrInstanceChanged,
        XrSessionChanged,
        XrBeginSession,
        XrSessionStateChanged,
        XrChangedSpaceApp,
        XrEndSession,
        XrDestroySession,
        XrDestroyInstance,
        XrIdle,
        XrReady,
        XrSynchronized,
        XrVisible,
        XrFocused,
        XrStopping,
        XrExiting,
        XrLossPending,
        XrInstanceLossPending,
        XrRestartRequested,
        XrRequestRestartLoop,
        XrRequestGetSystemLoop,
        XrExtensionsReady,
    }

    /// <summary>Mirrors OpenXRSettings.RenderMode.</summary>
    public enum RenderMode { MultiPass, SinglePassInstanced }
	
    /// <summary>Mirrors OpenXRSettings.DepthSubmissionMode.</summary>
    public enum DepthSubmissionMode
    {
        None,
        Depth16Bit,
        Depth24Bit,
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void ReceiveNativeEventDelegate(NativeEvent e, ulong payload);

    [DllImport(Lib, EntryPoint = "main_LoadOpenXRLibrary")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static extern bool LoadOpenXRLibrary(byte[] loaderPath);

    [DllImport(Lib, EntryPoint = "main_UnloadOpenXRLibrary")]
    public static extern void UnloadOpenXRLibrary();

    [DllImport(Lib, EntryPoint = "NativeConfig_SetCallbacks")]
    public static extern void SetCallbacks(ReceiveNativeEventDelegate callback);

    [DllImport(Lib, EntryPoint = "NativeConfig_SetApplicationInfo", CharSet = CharSet.Ansi)]
    public static extern void SetApplicationInfo(string applicationName, string applicationVersion, uint applicationVersionHash, string engineVersion);

    [DllImport(Lib, EntryPoint = "NativeConfig_GetProcAddressPtr")]
    public static extern IntPtr GetProcAddressPtr([MarshalAs(UnmanagedType.I1)] bool loaderDefault);

    [DllImport(Lib, EntryPoint = "NativeConfig_SetProcAddressPtrAndLoadStage1")]
    public static extern void SetProcAddressPtrAndLoadStage1(IntPtr func);

    [DllImport(Lib, EntryPoint = "NativeConfig_SetRenderMode")]
    public static extern void SetRenderMode(RenderMode renderMode);

    [DllImport(Lib, EntryPoint = "NativeConfig_GetRenderMode")]
    public static extern RenderMode GetRenderMode();

    [DllImport(Lib, EntryPoint = "NativeConfig_SetDepthSubmissionMode")]
    public static extern void SetDepthSubmissionMode(DepthSubmissionMode mode);

    [DllImport(Lib, EntryPoint = "NativeConfig_GetDepthSubmissionMode")]
    public static extern DepthSubmissionMode GetDepthSubmissionMode();

    [DllImport(Lib, EntryPoint = "NativeConfig_GetRuntimeName")]
    public static extern IntPtr GetRuntimeName();

    [DllImport(Lib, EntryPoint = "NativeConfig_SetSymmetricProjection")]
    public static extern void SetSymmetricProjection([MarshalAs(UnmanagedType.I1)] bool enabled);

    [DllImport(Lib, EntryPoint = "session_SetSuccessfullyInitialized")]
    public static extern void SetSuccessfullyInitialized([MarshalAs(UnmanagedType.I1)] bool value);

    [DllImport(Lib, EntryPoint = "session_InitializeSession")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static extern bool InitializeSession();

    [DllImport(Lib, EntryPoint = "session_CreateSessionIfNeeded")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static extern bool CreateSessionIfNeeded();

    [DllImport(Lib, EntryPoint = "session_BeginSession")]
    public static extern void BeginSession();

    [DllImport(Lib, EntryPoint = "session_EndSession")]
    public static extern void EndSession();

    [DllImport(Lib, EntryPoint = "session_RequestExitSession")]
    public static extern void RequestExitSession();

    [DllImport(Lib, EntryPoint = "session_DestroySession")]
    public static extern void DestroySession();

    [DllImport(Lib, EntryPoint = "messagepump_PumpMessageLoop")]
    public static extern void PumpMessageLoop();

    [DllImport(Lib, EntryPoint = "session_GetSessionState")]
    public static extern void GetSessionState(out int oldState, out int newState);

    /// <summary>Same wide-string encoding the package uses for the loader path on Windows.</summary>
    public static byte[] ToWideString(string s) => System.Text.Encoding.Unicode.GetBytes(s + '\0');
}

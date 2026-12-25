using System;
using System.Reflection;
using System.Runtime.InteropServices;
using RedLoader;
using TheForest.World;

namespace EternalWinter;

internal static class NativeJoinRefresh
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ConnectedFn(
        IntPtr instance,
        IntPtr connection,
        IntPtr methodInfo);

    private static DetourKit.NativeHook<ConnectedFn>? _hook;
    private static bool _loggedFailure;

    public static void Install()
    {
        if (_hook != null)
            return;

        try
        {
            var type = typeof(WeatherSystem).Assembly
                .GetType("CoopServerCallbacks", true)!;

            _hook = DetourKit.Hook<ConnectedFn>(
                type,
                "Connected",
                p => p.Length == 1,
                Body);
        }
        catch (Exception ex)
        {
            RLog.Warning(
                $"[EternalWinter] Join refresh unavailable: {ex.Message}");
        }
    }

    private static void Body(
        IntPtr instance,
        IntPtr connection,
        IntPtr methodInfo)
    {
        var hook = _hook;

        if (hook == null)
            return;

        try
        {
            if (Config.Enabled.Value &&
                global::BoltNetwork.isServer)
            {
                NativeSeasonSettings.Apply();

                const BindingFlags flags =
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.Static |
                    BindingFlags.Instance;

                var type = typeof(WeatherSystem).Assembly
                    .GetType("CoopServerInfo", true)!;

                var serverInfo =
                    type.GetProperty("_instance", flags)?.GetValue(null)
                    ?? type.GetField("_instance", flags)?.GetValue(null);

                if (serverInfo != null)
                {
                    var refresh = type.GetMethod(
                        "RefreshServerInfo",
                        flags,
                        null,
                        Type.EmptyTypes,
                        null);

                    refresh?.Invoke(serverInfo, null);

                    if (refresh != null)
                        RLog.Msg(
                            "[EternalWinter] Native join settings refreshed.");
                }
            }
        }
        catch (Exception ex)
        {
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                RLog.Warning(
                    $"[EternalWinter] Join refresh failed: {ex.Message}");
            }
        }

        hook.Original(instance, connection, methodInfo);
    }
}

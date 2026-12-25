
using System;
using RedLoader;
using Sons.Atmosphere;
using Sons.Environment;
using TheForest.World;

namespace EternalWinter;

internal static class NetworkWeatherHook
{
    private delegate void UpdateFn(IntPtr thisPtr, IntPtr methodInfo);

    private static DetourKit.NativeHook<UpdateFn>? _hook;
    private static bool _loggedFailure;
    private static long _nextWeatherLog;

    public static void Install()
    {
        if (_hook != null)
            return;

        _hook = DetourKit.Hook<UpdateFn>(
            typeof(NetworkWeather),
            "Update",
            parameters => parameters.Length == 0,
            Body);

        if (_hook == null)
            RLog.Error("[EternalWinter] NetworkWeather Update hook failed.");
    }

    private static void Body(IntPtr thisPtr, IntPtr methodInfo)
    {
        var hook = _hook;
        if (hook == null)
            return;

        hook.Original(thisPtr, methodInfo);

        try
        {
            if (!Config.Enabled.Value)
                return;

            if (!global::BoltNetwork.isServerOrNotRunning)
                return;

            var weather = new NetworkWeather(thisPtr);

            if (!weather._isServer || weather.entity == null || !weather.entity.isAttached || !weather.entity.isOwner)
                return;

            var state = weather.state;

            // Use native precipitation when conditions support snow.
            // Synchronize the host's current snow height.
            var snowManager = SnowHeightManager.Instance;

            if (snowManager != null)
            {
                float snowHeight = snowManager.CurrentSnowHeight;

                if (float.IsNaN(snowHeight) || float.IsInfinity(snowHeight))
                    return;

                // Vanilla LateUpdate handles native snow height.

                state.SnowHeight = snowHeight;

                long now = Environment.TickCount64;

                if (now >= _nextWeatherLog)
                {
                    _nextWeatherLog = now + 10000;

                    RLog.Msg(
                        $"[EternalWinter] Weather sync: " +
                        $"Season={SeasonsManager.ActiveSeason}, " +
                        $"HostSnowHeight={snowHeight:F3}, " +
                        $"NetworkSnowHeight={state.SnowHeight:F3}, " +
                        $"RainType={state.RainType}");
                }
            }
        }
        catch (Exception ex)
        {
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                RLog.Warning(
                    $"[EternalWinter] Network weather update failed: {ex.Message}");
            }
        }
    }
}















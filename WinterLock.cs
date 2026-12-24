using System;
using System.Runtime.InteropServices;
using RedLoader;
using Sons.Atmosphere;

namespace EternalWinter;

/// <summary>
/// Keeps the season calendar in Winter by making the three non-Winter
/// season durations very short and Winter extremely long.
/// The game's day counter and clock speed are not modified.
/// </summary>
internal static class WinterLock
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GetSeasonDurationsFn(
        IntPtr thisPtr,
        IntPtr spring,
        IntPtr summer,
        IntPtr autumn,
        IntPtr winter,
        IntPtr methodInfo);

    private const float NonWinterDurationDays = 0.01f;
    private const float WinterDurationDays = 1_000_000f;

    private static DetourKit.NativeHook<GetSeasonDurationsFn>? _hook;
    private static bool _loggedOverride;

    public static void Install()
    {
        if (_hook != null)
            return;

        _hook = DetourKit.Hook<GetSeasonDurationsFn>(
            typeof(SeasonsManager),
            "GetSeasonDurations",
            parameters => parameters.Length == 4,
            Body);

        if (_hook == null)
            RLog.Error("[EternalWinter] Winter lock could not be installed.");
    }

    private static unsafe void Body(
        IntPtr thisPtr,
        IntPtr spring,
        IntPtr summer,
        IntPtr autumn,
        IntPtr winter,
        IntPtr methodInfo)
    {
        var hook = _hook;
        if (hook == null)
            return;

        // Let the game calculate its normal values first.
        hook.Original(thisPtr, spring, summer, autumn, winter, methodInfo);

        try
        {
            float vanillaSpring = *(float*)spring;
            float vanillaSummer = *(float*)summer;
            float vanillaAutumn = *(float*)autumn;
            float vanillaWinter = *(float*)winter;

            *(float*)spring = NonWinterDurationDays;
            *(float*)summer = NonWinterDurationDays;
            *(float*)autumn = NonWinterDurationDays;
            *(float*)winter = WinterDurationDays;

            if (!_loggedOverride)
            {
                _loggedOverride = true;
                RLog.Msg(
                    System.Drawing.Color.Cyan,
                    "[EternalWinter] Winter calendar override active. " +
                    $"Vanilla durations=[{vanillaSpring:0.##}, {vanillaSummer:0.##}, " +
                    $"{vanillaAutumn:0.##}, {vanillaWinter:0.##}] days; " +
                    $"override=[{NonWinterDurationDays:0.##}, {NonWinterDurationDays:0.##}, " +
                    $"{NonWinterDurationDays:0.##}, {WinterDurationDays:0}] days.");
            }
        }
        catch (Exception ex)
        {
            // Never allow a managed exception to escape into the native game method.
            RLog.Warning($"[EternalWinter] could not apply the Winter calendar override: {ex.Message}");
        }
    }
}


using System;
using System.Runtime.InteropServices;
using RedLoader;
using Sons.Atmosphere;

namespace EternalWinter;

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

    private const float MinimumDurationDays = 0.01f;
    private const float MaximumDurationDays = 1_000_000f;

    private static DetourKit.NativeHook<GetSeasonDurationsFn>? _hook;
    private static bool _loggedOverride;
    private static bool _loggedDisabled;

    private static float _vanillaWinterDuration;
    private static float _vanillaSpringDuration;
    private static float _vanillaSummerDuration;
    private static float _vanillaAutumnDuration;

    public static float VanillaWinterDuration => _vanillaWinterDuration;

    public static float EffectiveWinterDuration =>
        ClampDuration(Config.WinterDuration.Value);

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

        hook.Original(thisPtr, spring, summer, autumn, winter, methodInfo);

        if (!global::BoltNetwork.isServerOrNotRunning)
            return;

        try
        {
            if (!Config.Enabled.Value)
            {
                if (!_loggedDisabled)
                {
                    _loggedDisabled = true;
                    RLog.Msg("[EternalWinter] Disabled. Using vanilla season durations.");
                }

                _loggedOverride = false;
                return;
            }

            _loggedDisabled = false;

            float skippedDuration = ClampDuration(
                Config.SkippedSeasonDuration.Value);

            float winterDuration = ClampDuration(
                Config.WinterDuration.Value);

            float vanillaSpring = *(float*)spring;
            float vanillaSummer = *(float*)summer;
            float vanillaAutumn = *(float*)autumn;
            float vanillaWinter = *(float*)winter;

            _vanillaWinterDuration = vanillaWinter;
            _vanillaSpringDuration = vanillaSpring;
            _vanillaSummerDuration = vanillaSummer;
            _vanillaAutumnDuration = vanillaAutumn;

            *(float*)spring = skippedDuration;
            *(float*)summer = skippedDuration;
            *(float*)autumn = skippedDuration;
            *(float*)winter = winterDuration;

            if (!_loggedOverride)
            {
                _loggedOverride = true;

                RLog.Msg(
                    System.Drawing.Color.Cyan,
                    "[EternalWinter] Winter calendar override active. " +
                    $"Vanilla=[{vanillaSpring:0.##}, {vanillaSummer:0.##}, " +
                    $"{vanillaAutumn:0.##}, {vanillaWinter:0.##}] days; " +
                    $"Override=[{skippedDuration:0.##}, {skippedDuration:0.##}, " +
                    $"{skippedDuration:0.##}, {winterDuration:0.##}] days.");
            }
        }
        catch (Exception ex)
        {
            RLog.Warning(
                $"[EternalWinter] Could not apply the Winter calendar override: {ex.Message}");
        }
    }

    public static bool TryGetVanillaWinterDay(out int day)
    {
        day = 0;

        var manager = SeasonsManager.Instance;
        if (manager == null)
            return false;

        if (_vanillaWinterDuration <= 0f)
        {
            manager.GetSeasonDurations(
                out _, out _, out _, out _);
        }

        float winterStart = _vanillaSpringDuration
            + _vanillaSummerDuration
            + _vanillaAutumnDuration;

        float cycle = winterStart + _vanillaWinterDuration;
        float offset = manager.GetStartingDayOffset();

        if (!float.IsFinite(cycle) ||
            !float.IsFinite(offset) ||
            _vanillaWinterDuration <= 0f ||
            cycle <= 0f)
            return false;

        double start = ((winterStart - offset) % cycle + cycle) % cycle;
        double candidate = Math.Ceiling(start);

        double phase = ((candidate + offset) % cycle + cycle) % cycle;

        if (phase < winterStart || phase + 1 > cycle ||
            candidate > int.MaxValue)
            return false;

        day = (int)candidate;
        return true;
    }

    public static bool TryMapWinterDay(int nativeDay, out int day)
    {
        if (!TryGetVanillaWinterDay(out day))
            return false;

        int firstDay = day;
        float cycle = _vanillaSpringDuration
            + _vanillaSummerDuration
            + _vanillaAutumnDuration
            + _vanillaWinterDuration;

        float winterStart = cycle - _vanillaWinterDuration;
        float offset = SeasonsManager.Instance.GetStartingDayOffset();

        int validDays = 0;

        for (int candidate = firstDay; candidate <= 1023; candidate++)
        {
            double phase = ((candidate + offset) % cycle + cycle) % cycle;

            if (phase < winterStart || phase + 1 > cycle)
                break;

            validDays++;
        }

        if (validDays == 0)
            return false;

        int position = ((nativeDay % validDays) + validDays) % validDays;
        day = firstDay + position;

        return true;
    }

    private static float ClampDuration(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            return MinimumDurationDays;

        return Math.Clamp(
            value,
            MinimumDurationDays,
            MaximumDurationDays);
    }
}




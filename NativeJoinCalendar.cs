using System;
using System.Runtime.InteropServices;
using RedLoader;
using Sons.Environment;

namespace EternalWinter;

internal static class NativeJoinCalendar
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ServerUpdateFn(
        IntPtr instance,
        IntPtr methodInfo);

    private static DetourKit.NativeHook<ServerUpdateFn>? _hook;
    private static long _nextUpdate;
    private static int _lastDay = -1;
    private static bool _loggedFailure;

    public static void Install()
    {
        if (_hook != null)
            return;

        _hook = DetourKit.Hook<ServerUpdateFn>(
            typeof(NetworkTimeOfDay),
            "ServerUpdate",
            p => p.Length == 0,
            Body);

        if (_hook == null)
            RLog.Error("[EternalWinter] Native join calendar hook failed.");
    }

    public static void Reset()
    {
        _nextUpdate = 0;
        _lastDay = -1;
        _loggedFailure = false;
        NativeSeasonSettings.Reset();
    }

    private static void Body(
        IntPtr instance,
        IntPtr methodInfo)
    {
        _hook!.Original(instance, methodInfo);

        if (!global::BoltNetwork.isServer)
            return;

        

        try
        {
            var calendar = new NetworkTimeOfDay(instance);

            if (!calendar.IsAttachedOwner())
                return;

            var state = calendar.entity.GetState<ITimeOfDayState>();

            if (state == null || state.TimeOfDay == null)
                return;

            int day = state.TimeOfDay[NetworkTimeOfDay.DayIndex];

            if (day < 0)
                return;

            long now = Environment.TickCount64;

            if (day == _lastDay && now < _nextUpdate)
                return;

            _lastDay = day;
            _nextUpdate = now + 5000;

            NativeSeasonSettings.ApplyForDay(day);
        }
        catch (Exception ex)
        {
            if (!_loggedFailure)
            {
                _loggedFailure = true;

                RLog.Warning(
                    $"[EternalWinter] Join calendar failed: {ex.Message}");
            }
        }
    }
}



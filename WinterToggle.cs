using System;
using RedLoader;
using Sons.Atmosphere;

namespace EternalWinter;

internal static class WinterToggle
{
    private static bool _applied;
    private static bool _originalLock;
    private static SeasonsManager.Season _originalSeason;
    private static IntPtr _managerPointer;
    private static bool _loggedFailure;

    public static void Apply(SeasonsManager manager)
    {
        if (!Config.Enabled.Value ||
            !global::BoltNetwork.isServerOrNotRunning)
            return;

        if (!_applied || _managerPointer != manager.Pointer)
        {
            _originalLock = manager._seasonIsLocked;
            _originalSeason = SeasonsManager.ActiveSeason;
            _managerPointer = manager.Pointer;
            _applied = true;
            NativeSeasonSettings.Apply();
        }

        manager._seasonIsLocked = true;

        if (SeasonsManager.ActiveSeason != SeasonsManager.Season.Winter)
            manager.SetSeason(SeasonsManager.Season.Winter);
    }

    public static void Tick()
    {
        if (!global::BoltNetwork.isServerOrNotRunning)
            return;

        try
        {
            var manager = SeasonsManager.Instance;

            if (manager == null)
                return;

            if (!Config.Enabled.Value)
            {
                NativeSeasonSettings.Restore();
                Restore(manager);
                return;
            }

            if (!_applied ||
                _managerPointer != manager.Pointer ||
                !manager._seasonIsLocked ||
                SeasonsManager.ActiveSeason != SeasonsManager.Season.Winter)
            {
                Apply(manager);
            }
        }
        catch (Exception ex)
        {
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                RLog.Warning(
                    $"[EternalWinter] Toggle update failed: {ex.Message}");
            }
        }
    }

    private static void Restore(SeasonsManager manager)
    {
        if (!_applied || manager.Pointer != _managerPointer)
            return;

        SnowPacing.RestoreAndReset();

        if (_originalLock)
        {
            manager._seasonIsLocked = true;
            manager.SetSeason(_originalSeason);
        }
        else
        {
            manager.UnlockSeason();
        }

        _applied = false;
        _managerPointer = IntPtr.Zero;

        RLog.Msg("[EternalWinter] Original season lock restored.");
    }

    public static void Reset()
    {

        NativeSeasonSettings.Restore();

        try
        {
            var manager = SeasonsManager.Instance;

            if (manager != null)
                Restore(manager);
        }
        catch (Exception ex)
        {
            RLog.Warning(
                $"[EternalWinter] Winter lock reset failed: {ex.Message}");
        }

        _applied = false;
        _managerPointer = IntPtr.Zero;
        _loggedFailure = false;
    }
}




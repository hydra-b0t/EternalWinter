
using System;
using RedLoader;
using Sons.Atmosphere;

namespace EternalWinter;

internal static class SnowPacing
{
    private struct Originals
    {
        public float ToWinterTime;
        public float ToWinterSpeed;
        public float ToWinterFarTime;
        public float ToWinterFarSpeed;
        public float ToDefaultTime;
        public float ToDefaultSpeed;
        public float ToDefaultFarTime;
        public float ToDefaultFarSpeed;
    }

    private static Originals _originals;
    private static bool _originalIsWinter;
    private static float _originalWinterTarget;
    private static bool _winterTargetApplied;
    private static bool _captured;
    private static bool _failed;
    private static bool _logged;
    private static float _appliedScale = 1f;
    private static IntPtr _managerPointer;

    public static void Tick()
    {
        if (_failed || !global::BoltNetwork.isServerOrNotRunning)
            return;

        try
        {
            var manager = SnowHeightManager.Instance;
            if (manager == null)
                return;

            if (!_captured || manager.Pointer != _managerPointer)
                Capture(manager);

            if (Config.Enabled.Value)
            {
                if (!_winterTargetApplied)
                {
                    _originalIsWinter = manager._isWinter;
                    _originalWinterTarget = manager._currentWinterFactorTarget;
                    _winterTargetApplied = true;
                }

                if (!manager._isWinter)
                    manager.SetIsWinter(true);
            }

            if (!Config.Enabled.Value)
                RestoreWinterTarget(manager);

            float desiredScale = 1f;

            if (Config.Enabled.Value)
            {
                float vanillaDuration = WinterLock.VanillaWinterDuration;
                float winterDuration = WinterLock.EffectiveWinterDuration;

                if (vanillaDuration <= 0f || winterDuration <= 0f)
                    return;

                desiredScale = vanillaDuration / winterDuration;
                desiredScale = Math.Clamp(desiredScale, 1f, 10000f);
            }

            if (Math.Abs(desiredScale - _appliedScale) < 0.0001f)
                return;

            Apply(manager, desiredScale);
        }
        catch (Exception ex)
        {
            _failed = true;
            RLog.Warning(
                $"[EternalWinter] Snow pacing disabled for this world: {ex.Message}");
        }
    }

    public static void RestoreAndReset()
    {
        try
        {
            var manager = SnowHeightManager.Instance;

            if (_captured &&
                manager != null &&
                manager.Pointer == _managerPointer)
            {
                {
                RestoreWinterTarget(manager);
                Apply(manager, 1f, false);
            }
            }
        }
        catch
        {
        }

        _captured = false;
        _winterTargetApplied = false;
        _failed = false;
        _logged = false;
        _appliedScale = 1f;
        _managerPointer = IntPtr.Zero;
    }

    private static void RestoreWinterTarget(SnowHeightManager manager)
    {
        if (!_winterTargetApplied)
            return;

        manager._isWinter = _originalIsWinter;
        manager._currentWinterFactorTarget = _originalWinterTarget;
        _winterTargetApplied = false;
    }

    private static void Capture(SnowHeightManager manager)
    {
        _originals = new Originals
        {
            ToWinterTime = manager._toWinterTransitionTime,
            ToWinterSpeed = manager._toWinterMaxSpeed,
            ToWinterFarTime = manager._toWinterFarTransitionTime,
            ToWinterFarSpeed = manager._toWinterFarMaxSpeed,

            ToDefaultTime = manager._toDefaultTransitionTime,
            ToDefaultSpeed = manager._toDefaultMaxSpeed,
            ToDefaultFarTime = manager._toDefaultFarTransitionTime,
            ToDefaultFarSpeed = manager._toDefaultFarMaxSpeed
        };

        _winterTargetApplied = false;
        _managerPointer = manager.Pointer;
        _captured = true;
        _appliedScale = 1f;
    }

    private static void Apply(
        SnowHeightManager manager,
        float scale,
        bool log = true)
    {
        manager._toWinterTransitionTime =
            _originals.ToWinterTime / scale;

        manager._toWinterMaxSpeed =
            _originals.ToWinterSpeed * scale;

        manager._toWinterFarTransitionTime =
            _originals.ToWinterFarTime / scale;

        manager._toWinterFarMaxSpeed =
            _originals.ToWinterFarSpeed * scale;

        manager._toDefaultTransitionTime =
            _originals.ToDefaultTime / scale;

        manager._toDefaultMaxSpeed =
            _originals.ToDefaultSpeed * scale;

        manager._toDefaultFarTransitionTime =
            _originals.ToDefaultFarTime / scale;

        manager._toDefaultFarMaxSpeed =
            _originals.ToDefaultFarSpeed * scale;

        _appliedScale = scale;

        if (log && !_logged && Math.Abs(scale - 1f) >= 0.0001f)
        {
            _logged = true;
            RLog.Msg(
                System.Drawing.Color.Cyan,
                $"[EternalWinter] Snow transition pacing x{scale:0.####}.");
        }
    }
}







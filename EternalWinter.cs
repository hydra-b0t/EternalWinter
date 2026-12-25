
using System;
using SonsSdk;
using SUI;
using RedLoader;
using Sons.Atmosphere;

namespace EternalWinter;

public class EternalWinter : SonsMod
{
    private static bool _snowPacingSubscribed;
    private static bool _coreInstalled;

    protected override void OnInitializeMod()
    {
        Config.Init();

        SdkEvents.BeforeLoadSave.Subscribe(StopSnowPacing);
        SdkEvents.BeforeLoadSave.Subscribe(InstallCore);
        SdkEvents.OnWorldExited.Subscribe(StopSnowPacing);
    }

    private static void InstallCore()
    {
        if (_coreInstalled)
            return;

        _coreInstalled = true;

        MultiplayerCompatibility.Install();

        WinterLock.Install();
        // SnowPublishHook reserved for experimental synchronization.
        
        NetworkWeatherHook.Install();
        NativeJoinCalendar.Install();
        NativeJoinRefresh.Install();
        // Preserve native calendar synchronization.
        // Preserve native sleep and time jumps.
        // Snowfall handled through native precipitation.
        // Preserve native snowfall probability.

        SdkEvents.AfterLoadSave.Subscribe(LogSeasonStateAfterLoad);

    }

    protected override void OnSdkInitialized()
    {
        InstallCore();
        CreateSettingsUI();
    }

    private void CreateSettingsUI()
    {
        var userContent = SUI.SUI.SVertical
            .Spacing(10f)
            - SUI.SUI.STextbox
                .Text("Winter Duration (days)")
                .Placeholder("1000000")
                .Value(Config.WinterDuration.Value.ToString(
                    System.Globalization.CultureInfo.InvariantCulture))
                .Notify(Config.SetWinterDuration)
            - SUI.SUI.STextbox
                .Text("Skipped Season Duration (days)")
                .Placeholder("0.01")
                .Value(Config.SkippedSeasonDuration.Value.ToString(
                    System.Globalization.CultureInfo.InvariantCulture))
                .Notify(Config.SetSkippedSeasonDuration);

        SettingsRegistry.CreateSettings(
            this,
            null,
            typeof(Config),
            userContent);
    }

    private static void SnowPacingTick()
    {
        WinterToggle.Tick();
        SnowPacing.Tick();
    }

    private static void StartSnowPacing()
    {
        GlobalEvents.OnUpdate.Unsubscribe(SnowPacingTick);
        GlobalEvents.OnUpdate.Subscribe(SnowPacingTick);
        _snowPacingSubscribed = true;
    }

    private static void StopSnowPacing()
    {
        if (_snowPacingSubscribed)
        {
            GlobalEvents.OnUpdate.Unsubscribe(SnowPacingTick);
            _snowPacingSubscribed = false;
        }

        WinterToggle.Reset();
        NativeJoinCalendar.Reset();
        SnowPacing.RestoreAndReset();
    }

    private static void LogSeasonStateAfterLoad()
    {
        if (!global::BoltNetwork.isServerOrNotRunning)
            return;

        if (!Config.Enabled.Value)
            return;

        try
        {
            var manager = SeasonsManager.Instance;

            if (manager == null)
            {
                RLog.Warning(
                    "[EternalWinter] AfterLoadSave: SeasonsManager.Instance is null.");
                return;
            }

            NativeSeasonSettings.Apply();
            manager.GetSeasonDurations(out _, out _, out _, out _);
            WinterToggle.Apply(manager);

            RLog.Msg(
                $"[EternalWinter] AfterLoadSave: " +
                $"ActiveSeason={SeasonsManager.ActiveSeason}");

            var properties = manager.GetActiveSeasonProperties();

            RLog.Msg(
                $"[EternalWinter] Active season properties: " +
                $"{(properties == null ? "null" : properties.ToString())}");
        }
        catch (Exception ex)
        {
            RLog.Warning($"[EternalWinter] AfterLoadSave failed: {ex}");
        }
    }

    protected override void OnGameStart()
    {
        InstallCore();
        MultiplayerCompatibility.BeginSession();

        if (!global::BoltNetwork.isServerOrNotRunning)
        {
            RLog.Msg(
                "[EternalWinter] Client detected. Season is host-controlled.");
            return;
        }

        StartSnowPacing();

        if (!Config.Enabled.Value)
            return;

        try
        {
            var manager = SeasonsManager.Instance;

            if (manager == null)
            {
                RLog.Warning(
                    "[EternalWinter] OnGameStart: SeasonsManager.Instance is null.");
                return;
            }

            NativeSeasonSettings.Apply();
            manager.GetSeasonDurations(out _, out _, out _, out _);
            WinterToggle.Apply(manager);

            RLog.Msg(
                $"[EternalWinter] OnGameStart: ActiveSeason={SeasonsManager.ActiveSeason}");
        }
        catch (Exception ex)
        {
            RLog.Warning($"[EternalWinter] OnGameStart failed: {ex}");
        }
    }
}



















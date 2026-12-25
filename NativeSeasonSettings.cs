using System;
using System.Collections.Generic;
using System.Reflection;
using RedLoader;

namespace EternalWinter;

internal static class NativeSeasonSettings
{
    private static bool _loggedFailure;
    private static int _latestDay;

    private const int RealisticSeasonDays = 91;

    private const string StartingSeasonKey =
        "GameSetting.Environment.StartingSeason";

    private const string SeasonLengthKey =
        "GameSetting.Environment.SeasonLength";

    private static readonly string[] Seasons =
    {
        "Spring", "Summer", "Autumn", "Winter"
    };

    private static readonly Dictionary<string, string> Originals = new();
    private static readonly Dictionary<string, string> LastWritten = new();

    public static void Reset()
    {
        Originals.Clear();
        LastWritten.Clear();
        _latestDay = 0;
        _loggedFailure = false;
    }

    private static (MethodInfo Get, MethodInfo Set) Resolve()
    {
        var type = Type.GetType(
            "Sons.Gameplay.GameSetup.GameSetupManager, Sons.Gameplay.GameSetup",
            true)!;

        var signature = new[] { typeof(string), typeof(string) };

        return (
            type.GetMethod("GetSetting", signature)!,
            type.GetMethod("SetSetting", signature)!
        );
    }

    public static void Apply()
    {
        ApplyForDay(_latestDay);
    }

    public static void ApplyForDay(int day)
    {
        if (!global::BoltNetwork.isServer || day < 0)
            return;

        _latestDay = day;

        if (!Config.Enabled.Value)
            return;

        try
        {
            int block = (day / RealisticSeasonDays) % 4;
            int startingSeason = (3 - block + 4) % 4;

            var (get, set) = Resolve();

            ApplySetting(
                get, set, SeasonLengthKey,
                "Realistic", "Default");

            ApplySetting(
                get, set, StartingSeasonKey,
                Seasons[startingSeason], "Summer");
        }
        catch (Exception ex)
        {
            LogFailure(ex);
        }
    }

    private static void ApplySetting(
        MethodInfo get,
        MethodInfo set,
        string key,
        string value,
        string fallback)
    {
        var current = get.Invoke(
            null, new object[] { key, fallback }) as string;

        if (string.IsNullOrEmpty(current))
            current = fallback;

        if (string.Equals(
            current, value, StringComparison.OrdinalIgnoreCase))
            return;

        if (!Originals.ContainsKey(key))
            Originals[key] = current;

        set.Invoke(null, new object[] { key, value });

        LastWritten[key] = value;

        var confirmed = get.Invoke(
            null, new object[] { key, "" }) as string;

        if (!string.Equals(
            confirmed, value, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Native setting rejected: {key} = {value}");
        }

        RLog.Msg(
            $"[EternalWinter] Native setting applied: {key} = {value}");
    }

    public static void Restore()
    {
        if (!global::BoltNetwork.isServer || Originals.Count == 0)
            return;

        try
        {
            var (get, set) = Resolve();

            foreach (var key in new List<string>(Originals.Keys))
            {
                string original = Originals[key];

                var current = get.Invoke(
                    null, new object[] { key, original }) as string;

                if (LastWritten.TryGetValue(key, out string? last) &&
                    string.Equals(
                        current, last, StringComparison.OrdinalIgnoreCase))
                {
                    set.Invoke(null, new object[] { key, original });

                    var confirmed = get.Invoke(
                        null, new object[] { key, "" }) as string;

                    if (!string.Equals(
                        confirmed, original,
                        StringComparison.OrdinalIgnoreCase))
                        continue;

                    RLog.Msg(
                        $"[EternalWinter] Native setting restored: {key} = {original}");
                }

                Originals.Remove(key);
                LastWritten.Remove(key);
            }
        }
        catch (Exception ex)
        {
            LogFailure(ex);
        }
    }

    private static void LogFailure(Exception ex)
    {
        if (_loggedFailure)
            return;

        _loggedFailure = true;

        RLog.Warning(
            $"[EternalWinter] Native season settings failed: {ex.Message}");
    }
}

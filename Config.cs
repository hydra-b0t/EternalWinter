using System.Globalization;
using RedLoader;
using SonsSdk.Attributes;

namespace EternalWinter;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; } = null!;

    [SettingsUiInclude]
    public static ConfigEntry<bool> Enabled { get; private set; } = null!;

    public static ConfigEntry<float> WinterDuration { get; private set; } = null!;
    public static ConfigEntry<float> SkippedSeasonDuration { get; private set; } = null!;

    public static ConfigEntry<bool> FreezeClientCalendar { get; private set; } = null!;

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory(
            "EternalWinter",
            "EternalWinter",
            "EternalWinter.cfg");

        FreezeClientCalendar = Category.CreateEntry("FreezeClientCalendar", false, "Freeze Client Calendar", "Preserve vanilla client winter using a fixed network day.");

        Enabled = Category.CreateEntry(
            "Enabled",
            true,
            "Enable EternalWinter",
            "Keeps the game calendar in Winter.");

        WinterDuration = Category.CreateEntry(
            "WinterDuration",
            1_000_000f,
            "Winter Duration",
            "Duration of Winter in in-game days.");

        WinterDuration.SetRange(0.01f, 1_000_000f);

        SkippedSeasonDuration = Category.CreateEntry(
            "SkippedSeasonDuration",
            0.01f,
            "Skipped Season Duration",
            "Duration of Spring, Summer and Autumn in in-game days.");

        SkippedSeasonDuration.SetRange(0.01f, 1_000_000f);
    }

    public static void SetWinterDuration(string value)
    {
        SetDuration(WinterDuration, value);
    }

    public static void SetSkippedSeasonDuration(string value)
    {
        SetDuration(SkippedSeasonDuration, value);
    }

    private static void SetDuration(ConfigEntry<float> entry, string value)
    {
        if (float.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out float parsed) &&
            !float.IsNaN(parsed) &&
            !float.IsInfinity(parsed) &&
            parsed >= 0.01f &&
            parsed <= 1_000_000f)
        {
            entry.Value = parsed;
        }
    }

    public static void OnSettingsUiClosed()
    {
        Category?.SaveToFile();
    }
}







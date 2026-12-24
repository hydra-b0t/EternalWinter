using RedLoader;

namespace EternalWinter;

public static class Config
{
    public static ConfigCategory Category { get; private set; } = null!;

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory(
            "EternalWinter",
            "EternalWinter",
            "EternalWinter.cfg");
    }

    public static void OnSettingsUiClosed()
    {
    }
}
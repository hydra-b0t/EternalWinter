using RedLoader;

namespace EternalWinter;

internal static class MultiplayerCompatibility
{
    private static bool _installed;

    public static bool IsReady => true;

    public static void Install()
    {
        if (_installed)
            return;

        _installed = true;
        RLog.Msg("[EternalWinter] Host-only multiplayer compatibility enabled.");
    }

    public static void BeginSession()
    {
        if (global::BoltNetwork.isServer)
        {
            RLog.Msg(
                "[EternalWinter] Host session started. " +
                "Experimental host-only weather synchronization active.");
        }
    }
}

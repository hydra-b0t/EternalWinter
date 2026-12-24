using SonsSdk;

namespace EternalWinter;

public class EternalWinter : SonsMod
{
    protected override void OnInitializeMod()
    {
        Config.Init();
    }

    protected override void OnSdkInitialized()
    {
        WinterLock.Install();
    }

    protected override void OnGameStart()
    {
    }
}
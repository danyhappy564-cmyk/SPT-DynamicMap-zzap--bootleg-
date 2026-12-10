using BepInEx.Unity.IL2CPP;

namespace DynamicMaps.ExternalModSupport
{
    public static class ModDetection
    {
        public static bool HeliCrashLoaded { get; private set; }

        public static void CheckforMods()
        {
            // SamSWAT's HeliCrashSites
            HeliCrashLoaded = IL2CPPChainloader.Instance.Plugins.ContainsKey("com.SamSWAT.HeliCrash.ArysReloaded");
        }
    }
}

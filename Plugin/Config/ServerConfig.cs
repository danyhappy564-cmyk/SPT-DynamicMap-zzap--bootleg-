using System;
using System.Text.Json;
using System.Threading.Tasks;
using EFT.Communications;
using SPTushonka.Common.Http;

namespace DynamicMaps.Config
{
    /// <summary>What the server allows to be shown in raid. Nothing is allowed until the server has answered.</summary>
    public sealed class ServerConfig
    {
        public bool AllowShowFriendlyPlayerMarkersInRaid { get; set; }
        public bool AllowShowEnemyPlayerMarkersInRaid { get; set; }
        public bool AllowShowBossMarkersInRaid { get; set; }
        public bool AllowShowScavMarkersInRaid { get; set; }

        public static ServerConfig Current { get; private set; } = new();

        internal static async Task LoadAsync()
        {
            try
            {
                var payload = await RequestHandler.GetJsonAsync("/dynamicmaps/load");
                Current = JsonSerializer.Deserialize<ServerConfig>(payload, JsonSerializerOptions.Web) ?? new();
                Plugin.Log.LogInfo("Loaded server config");
                Plugin.Instance.Map?.ReadConfig();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Failed to load the server config: {e}");
                NotificationManager.DisplayWarningNotification("Failed to load Dynamic Maps server config - check the server");
            }
        }
    }
}

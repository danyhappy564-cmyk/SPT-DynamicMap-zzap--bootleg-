using System;
using System.Collections.Generic;
using DynamicMaps.Data;
using DynamicMaps.DynamicMarkers;
using DynamicMaps.UI.Components;
using DynamicMaps.Utils;
using EFT.Quests;

namespace DynamicMaps
{
    public class QuestMarkerProvider : IDynamicMarkerProvider
    {
        private List<MapMarker> _questMarkers = [];
        // the same delegate objects have to be handed back to stop listening
        private readonly List<(Quest Quest, Il2CppSystem.Action<Quest> Condition, Il2CppSystem.Action<Quest, bool> Status)> _watched = [];
        private MapView _map;

        public void OnShowInRaid(MapView map)
        {
            if (GameUtils.IsScavRaid())
            {
                return;
            }

            _map = map;
            WatchQuests();
            RefreshMarkers();
        }

        public void OnHideInRaid(MapView map)
        {
            StopWatching();
            TryRemoveMarkers();
        }

        public void OnMapChanged(MapView map, MapDef mapDef)
        {
            if (!GameUtils.IsInRaid() || GameUtils.IsScavRaid())
            {
                return;
            }

            _map = map;
            WatchQuests();
            RefreshMarkers();
        }

        public void OnRaidEnd(MapView map)
        {
            StopWatching();
            QuestUtils.DiscardQuestData();
            TryRemoveMarkers();
        }

        public void OnDisable(MapView map)
        {
            StopWatching();
            TryRemoveMarkers();
        }

        // zzap: from acidphantasm's 1.3.1 - a finished objective loses its marker while the map stays open
        private void WatchQuests()
        {
            StopWatching();

            var quests = GameUtils.GetMainPlayer()?.QuestController?.Quests;
            if (quests == null)
            {
                return;
            }

            foreach (var quest in quests.ToManagedList())
            {
                if (quest == null)
                {
                    continue;
                }

                Il2CppSystem.Action<Quest> condition = (Action<Quest>)(_ => RefreshMarkers());
                Il2CppSystem.Action<Quest, bool> status = (Action<Quest, bool>)((_, _) => RefreshMarkers());
                quest.add_OnConditionChanged(condition);
                quest.add_OnStatusChanged(status);
                _watched.Add((quest, condition, status));
            }
        }

        private void StopWatching()
        {
            foreach (var (quest, condition, status) in _watched)
            {
                quest.remove_OnConditionChanged(condition);
                quest.remove_OnStatusChanged(status);
            }
            _watched.Clear();
        }

        private void RefreshMarkers()
        {
            if (_map == null || !GameUtils.IsInRaid())
            {
                return;
            }

            // the game calls this from its own quest code: a map error must not reach it
            try
            {
                TryRemoveMarkers();
                AddQuestObjectiveMarkers(_map);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Quest markers could not be refreshed: {e}");
            }
        }

        private void AddQuestObjectiveMarkers(MapView map)
        {
            QuestUtils.TryCaptureQuestData();

            var player = GameUtils.GetMainPlayer();

            var markerDefs = QuestUtils.GetMarkerDefsForPlayer(player);
            foreach (var markerDef in markerDefs)
            {
                var marker = map.AddMapMarker(markerDef);
                _questMarkers.Add(marker);
            }
        }

        private void TryRemoveMarkers()
        {
            foreach (var marker in _questMarkers)
            {
                marker.ContainingMapView.RemoveMapMarker(marker);
            }
            _questMarkers.Clear();
        }

        public void OnShowOutOfRaid(MapView map)
        {
            // do nothing
        }

        public void OnHideOutOfRaid(MapView map)
        {
            // do nothing
        }
    }
}

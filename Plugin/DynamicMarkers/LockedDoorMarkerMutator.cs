using System;
using System.Collections.Generic;
using System.IO;
using DynamicMaps.Data;
using DynamicMaps.UI.Components;
using DynamicMaps.Utils;
using EFT.InventoryLogic;
using UnityEngine;

namespace DynamicMaps.DynamicMarkers
{
    public class LockedDoorMarkerMutator : IDynamicMarkerProvider
    {
        // FIXME: move to configuration somehow
        private static string doorWithKeyPath = Path.Combine(Plugin.Path, "Markers/door_with_key.png");
        private static string doorWithLockPath = Path.Combine(Plugin.Path, "Markers/door_with_lock.png");

        private InventoryController _inventory;
        private Il2CppSystem.Action<AddItemEventArgs> _added;
        private Il2CppSystem.Action<RemoveItemEventArgs> _removed;

        public void OnShowInRaid(MapView map)
        {
            WatchInventory(map);
            UpdateDoors(map);
        }

        // zzap: from acidphantasm's 1.3.1 - picking up or dropping a key repaints its doors while the map stays open
        private void WatchInventory(MapView map)
        {
            StopWatching();

            _inventory = GameUtils.GetMainPlayer()?.InventoryController;
            if (_inventory == null)
            {
                return;
            }

            _added = (Action<AddItemEventArgs>)(args => OnItemMoved(map, args.Item, args.Status));
            _removed = (Action<RemoveItemEventArgs>)(args => OnItemMoved(map, args.Item, args.Status));
            _inventory.add_AddItemEvent(_added);
            _inventory.add_RemoveItemEvent(_removed);
        }

        private void StopWatching()
        {
            if (_inventory != null)
            {
                _inventory.remove_AddItemEvent(_added);
                _inventory.remove_RemoveItemEvent(_removed);
            }
            _inventory = null;
        }

        private void OnItemMoved(MapView map, Item item, CommandStatus status)
        {
            if (status != CommandStatus.Succeed || item == null)
            {
                return;
            }

            // the game calls this from its own inventory code: a map error must not reach it
            try
            {
                var moved = ItemIds(item);
                foreach (var marker in map.GetMapMarkersByCategory("LockedDoor"))
                {
                    if (!string.IsNullOrWhiteSpace(marker.AssociatedItemId) && moved.Contains(marker.AssociatedItemId))
                    {
                        UpdateDoors(map);
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Locked doors could not be refreshed: {e}");
            }
        }

        private void UpdateDoors(MapView map)
        {
            var carried = ItemIds(GameUtils.GetMainPlayer().Inventory.Equipment);
            var markers = map.GetMapMarkersByCategory("LockedDoor");

            foreach (var marker in markers)
            {
                if (string.IsNullOrWhiteSpace(marker.AssociatedItemId))
                {
                    continue;
                }

                var hasKey = carried.Contains(marker.AssociatedItemId);

                marker.Image.sprite = hasKey
                    ? TextureUtils.GetOrLoadCachedSprite(doorWithKeyPath)
                    : TextureUtils.GetOrLoadCachedSprite(doorWithLockPath);

                marker.Color = hasKey
                    ? Color.green
                    : Color.red;
            }
        }

        public void OnShowOutOfRaid(MapView map)
        {
            var inventory = GameUtils.GetPlayerProfile().Inventory;
            var stash = ItemIds(inventory.Stash);
            var equipment = ItemIds(inventory.Equipment);
            var markers = map.GetMapMarkersByCategory("LockedDoor");

            foreach (var marker in markers)
            {
                if (string.IsNullOrWhiteSpace(marker.AssociatedItemId))
                {
                    continue;
                }

                var keyInStash = stash.Contains(marker.AssociatedItemId);
                var keyInEquipment = equipment.Contains(marker.AssociatedItemId);

                // change icon
                marker.Image.sprite = (keyInStash || keyInEquipment)
                    ? TextureUtils.GetOrLoadCachedSprite(doorWithKeyPath)
                    : TextureUtils.GetOrLoadCachedSprite(doorWithLockPath);

                // change color
                marker.Color = keyInEquipment
                    ? Color.green
                    : keyInStash
                        ? Color.yellow
                        : Color.red;
            }
        }

        // read once per map instead of once per door
        private static HashSet<string> ItemIds(Item container)
        {
            var ids = new HashSet<string>();
            foreach (var item in container.GetAllItems().ToManagedList())
            {
                ids.Add(item.TemplateId.ToString());
            }

            return ids;
        }

        public void OnMapChanged(MapView map, MapDef mapDef)
        {
            if (GameUtils.IsInRaid())
            {
                OnShowInRaid(map);
            }
            else
            {
                OnShowOutOfRaid(map);
            }
        }

        public void OnDisable(MapView map)
        {
            StopWatching();
            var markers = map.GetMapMarkersByCategory("LockedDoor");

            // replace all markers with yellow and with lock
            foreach (var marker in markers)
            {
                if (string.IsNullOrWhiteSpace(marker.AssociatedItemId))
                {
                    continue;
                }

                marker.Image.sprite = TextureUtils.GetOrLoadCachedSprite(doorWithLockPath);
                marker.Color = Color.yellow;
            }
        }

        public void OnRaidEnd(MapView map)
        {
            StopWatching();
        }

        public void OnHideInRaid(MapView map)
        {
            StopWatching();
        }

        public void OnHideOutOfRaid(MapView map)
        {
            // do nothing
        }
    }
}

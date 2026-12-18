using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO.Dungeons;

public class RoomExtras : MonoBehaviour
{
    public int PlacementLimit = 0;
    public string PlacementGroup = string.Empty;

    [HideInInspector]
    public static Dictionary<string, int> placements = new Dictionary<string, int>();

    private static string lastRoomPlaced = string.Empty;

    [HarmonyPatch]
    private static class Patches
    {
        [HarmonyPatch(typeof(DungeonGenerator), nameof(DungeonGenerator.Generate), typeof(int), typeof(ZoneSystem.SpawnMode))]
        [HarmonyPrefix]
        private static void OnDungeonGeneratorGenerate() => RoomExtras.OnDungeonGeneratorGenerate();

        [HarmonyPatch(typeof(DungeonGenerator), nameof(DungeonGenerator.PlaceOneRoom))]
        [HarmonyPostfix]
        private static void OnDungeonGeneratorPlaceOneRoom(bool __result) => RoomExtras.OnDungeonGeneratorPlaceOneRoom(__result);

        [HarmonyPatch(typeof(DungeonGenerator), nameof(DungeonGenerator.PlaceRoom), typeof(RoomConnection), typeof(DungeonDB.RoomData), typeof(ZoneSystem.SpawnMode))]
        [HarmonyPostfix]
        private static void OnDungeonGeneratorPlaceRoom(bool __result, DungeonDB.RoomData roomData) => RoomExtras.OnDungeonGeneratorPlaceRoom(__result, roomData);
    }

    private static void OnDungeonGeneratorGenerate()
    {
        placements.Clear();
    }

    private static void OnDungeonGeneratorPlaceRoom(bool result, DungeonDB.RoomData roomData)
    {
        if (result)
            lastRoomPlaced = roomData.RoomInPrefab.name;
    }

    private static void OnDungeonGeneratorPlaceOneRoom(bool wasPlaced)
    {
        if (!wasPlaced || string.IsNullOrEmpty(lastRoomPlaced)) return;

        DungeonDB.RoomData roomData = DungeonGenerator.m_availableRooms
            .FirstOrDefault(r => string.Equals(lastRoomPlaced, r.RoomInPrefab.name));

        if (roomData != null) CountPlacement(roomData);
    }

    // Counts one placement of the room and removes it from the available rooms when it reaches its
    // placement limit. Call this for a room placed outside DungeonGenerator.PlaceOneRoom.
    // The count starts at 0 for each room or group on its first placement. (Starting the counts in
    // SetupAvailableRooms did not work: the room prefabs are not loaded yet at that point, so most
    // dungeons had no limit.)
    public static void CountPlacement(DungeonDB.RoomData roomData)
    {
        if (!roomData.RoomInPrefab.TryGetComponent(out RoomExtras extras) || extras.PlacementLimit == 0) return;

        bool inGroup = !string.IsNullOrEmpty(extras.PlacementGroup);
        string key = inGroup ? extras.PlacementGroup : extras.name;
        placements.TryGetValue(key, out int count);
        placements[key] = ++count;
        if (count < extras.PlacementLimit) return;

        if (inGroup)
        {
            Debug.Log($"[{nameof(RoomExtras)}] Removing group {extras.PlacementGroup}, limit reached {count}");
            DungeonGenerator.m_tempRooms.RemoveAll(r => r.RoomInPrefab.TryGetComponent(out RoomExtras re) && re.PlacementGroup == extras.PlacementGroup);
            DungeonGenerator.m_availableRooms.RemoveAll(r => r.RoomInPrefab.TryGetComponent(out RoomExtras re) && re.PlacementGroup == extras.PlacementGroup);
        }
        else
        {
            Debug.Log($"[{nameof(RoomExtras)}] Removing {extras.name}, limit reached {count}");
            DungeonGenerator.m_tempRooms.Remove(roomData);
            DungeonGenerator.m_availableRooms.Remove(roomData);
        }
    }
}

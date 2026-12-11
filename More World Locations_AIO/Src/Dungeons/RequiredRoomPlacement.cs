using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using More_World_Locations_AIO.Dungeons.Packs;
using UnityEngine;

namespace More_World_Locations_AIO.Dungeons;

// Vanilla DungeonGenerator only uses m_requiredRooms to stop placing rooms early, once
// m_minRequiredRooms of them are placed. It never forces a required room into the dungeon, so a
// dungeon can miss one (for example the Underground Ruins solution room). For MWL dungeon packs:
// - keep placing rooms until every required room is placed (or m_maxRooms is reached);
// - when half of m_minRooms are placed, place each missing required room on an open connection,
//   while the dungeon still has free space for large rooms;
// - after the room pass, place any room that is still missing, before end caps close the
//   remaining connections.
public static class RequiredRoomPlacement
{
    [HarmonyPatch(typeof(DungeonGenerator), nameof(DungeonGenerator.PlaceRooms))]
    private static class PlaceRoomsPatch
    {
        private static void Prefix(DungeonGenerator __instance)
        {
            if (AppliesTo(__instance))
            {
                __instance.m_minRequiredRooms = __instance.m_requiredRooms.Count;
            }
        }

        private static void Postfix(DungeonGenerator __instance, ZoneSystem.SpawnMode mode)
        {
            if (AppliesTo(__instance))
            {
                PlaceMissingRooms(__instance, mode, logFailures: true);
            }
        }
    }

    [HarmonyPatch(typeof(DungeonGenerator), nameof(DungeonGenerator.PlaceOneRoom))]
    private static class PlaceOneRoomPatch
    {
        // Run after RoomExtras counts the room that PlaceOneRoom placed, so that the room placed
        // here does not replace it as RoomExtras' last placed room.
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(DungeonGenerator __instance, ZoneSystem.SpawnMode mode, bool __result)
        {
            if (__result
                && DungeonGenerator.m_placedRooms.Count == Mathf.Max(2, __instance.m_minRooms / 2)
                && AppliesTo(__instance))
            {
                PlaceMissingRooms(__instance, mode, logFailures: false);
            }
        }
    }

    private static bool AppliesTo(DungeonGenerator generator)
    {
        return generator.m_requiredRooms.Count > 0
               && DungeonPackDB.IsPackGenerator(global::Utils.GetPrefabName(generator.gameObject));
    }

    private static void PlaceMissingRooms(DungeonGenerator generator, ZoneSystem.SpawnMode mode, bool logFailures)
    {
        foreach (string roomName in generator.m_requiredRooms)
        {
            if (DungeonGenerator.m_placedRooms.Any(room => room.gameObject.name == roomName))
            {
                continue;
            }

            DungeonDB.RoomData? roomData = DungeonGenerator.m_availableRooms
                .FirstOrDefault(room => room.RoomInPrefab.name == roomName);
            if ((roomData == null || !TryPlace(generator, roomData, mode)) && logFailures)
            {
                More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogWarning(
                    $"RequiredRoomPlacement: could not place required room {roomName} in {generator.name} at {generator.transform.position}");
            }
        }
    }

    private static bool TryPlace(DungeonGenerator generator, DungeonDB.RoomData roomData, ZoneSystem.SpawnMode mode)
    {
        Room room = roomData.RoomInPrefab;
        List<RoomConnection> candidates = DungeonGenerator.m_openConnections
            .Where(connection => room.HaveConnection(connection) && connection.m_placeOrder >= room.m_minPlaceOrder)
            .ToList();

        // Random is seeded by DungeonGenerator.Generate, so the order is the same for the same seed.
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }

        foreach (RoomConnection connection in candidates)
        {
            if (generator.PlaceRoom(connection, roomData, mode))
            {
                RoomExtras.CountPlacement(roomData);
                return true;
            }
        }

        return false;
    }
}

using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO.Dungeons;

[HarmonyPatch(typeof(DungeonGenerator))]
internal static class CatacombPassage
{
    internal const string Generator = "DG_CatacombDungeon";
    private const string Entrance = "CD_Entrance2";
    private const string Hallway = "CD_Lower_Hallway5";
    private const string Socket = "Lower_entrance";

    [HarmonyPostfix, HarmonyPatch(nameof(DungeonGenerator.PlaceRooms))]
    private static void CompletePassage(DungeonGenerator __instance, ZoneSystem.SpawnMode mode)
    {
        if (global::Utils.GetPrefabName(__instance.gameObject) != Generator) return;

        // Keep the seeded layout when the random pass already joined the stairs.
        RoomConnection stairs = DungeonGenerator.m_openConnections.FirstOrDefault(IsStairs);
        if (stairs != null)
        {
            DungeonDB.RoomData hallway = DungeonGenerator.m_availableRooms.Find(room => room.Hash == Hallway.GetStableHashCode());
            if (hallway != null) __instance.PlaceRoom(stairs, hallway, mode);
        }

        // Only the ordinary lower passage has caps. This also seals the unused
        // entrance of a second hallway placed from a cell or the opposite end.
        foreach (RoomConnection connection in DungeonGenerator.m_openConnections)
        {
            if (connection.m_type == Socket) connection.m_type = "Lower";
        }
    }

    private static bool IsStairs(RoomConnection connection) =>
        connection.m_type == Socket && connection.transform.parent.name == Entrance;

    internal static bool HasPassage(DungeonGenerator generator)
    {
        RoomConnection[] connections = generator.GetComponentsInChildren<RoomConnection>();
        RoomConnection stairs = connections.FirstOrDefault(IsStairs);
        return stairs != null && connections.Any(other => other.transform.parent.name == Hallway
            && other.m_type == Socket && stairs.TestContact(other)
            && Vector3.Dot(stairs.transform.forward, other.transform.forward) < -0.99f);
    }

    [HarmonyPostfix, HarmonyPatch(nameof(DungeonGenerator.Spawn))]
    private static void SealSavedGaps(DungeonGenerator __instance)
    {
        if (global::Utils.GetPrefabName(__instance.gameObject) != Generator) return;

        // A saved door can already be open. Add local geometry after the saved
        // rooms load, without regenerating the dungeon or writing to the save.
        RoomConnection[] connections = __instance.GetComponentsInChildren<RoomConnection>();
        foreach (RoomConnection socket in connections)
        {
            if (socket.m_type != Socket || connections.Any(other => other != socket && socket.TestContact(other))) continue;
            DungeonDB.RoomData cap = DungeonDB.instance.GetRoom("CD_Lower_Endcap1".GetStableHashCode());
            if (cap == null) return;
            Random.State state = Random.state;
            try
            {
                socket.m_type = "Lower";
                __instance.PlaceRoom(socket, cap, ZoneSystem.SpawnMode.Client);
            }
            finally
            {
                socket.m_type = Socket;
                Random.state = state;
            }
        }
    }
}

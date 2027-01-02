using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

// Vanilla only clears vegetation in the location's own zone. Continue the path
// into adjacent zones, including zones generated before the tower spawns.
[HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
internal static class TalonApproach
{
    private static readonly Vector3[] Path =
    {
        new(-12, 0, -40), new(-12, 0, -16), new(-16, 0, -8), new(-18, 0, 0),
        new(-16, 0, 8), new(-10, 0, 14), new(0, 0, 17), new(9, 0, 15),
        new(15, 0, 12), new(15, 0, 9), new(8, 0, 9)
    };

    private static void Prefix(ZoneSystem __instance, Vector2s zoneID, List<ZoneSystem.ClearArea> clearAreas)
    {
        for (int x = zoneID.x - 1; x <= zoneID.x + 1; x++)
        for (int z = zoneID.y - 1; z <= zoneID.y + 1; z++)
        {
            if (!__instance.m_locationInstances.TryGetValue(new Vector2s(x, z), out ZoneSystem.LocationInstance site)
                || site.m_location.m_prefabName != ChoosingSite.Talon) continue;

            for (int i = 1; i < Path.Length; i++)
            {
                int count = Mathf.CeilToInt(Vector3.Distance(Path[i - 1], Path[i]) / 2);
                for (int j = 0; j < count; j++)
                {
                    Vector3 p = site.m_position + Vector3.Lerp(Path[i - 1], Path[i], (float)j / count);
                    if (global::Utils.DistanceXZ(p, ZoneSystem.GetZonePos(zoneID)) < 49)
                        clearAreas.Add(new ZoneSystem.ClearArea(p, 3));
                }
            }
        }
    }
}

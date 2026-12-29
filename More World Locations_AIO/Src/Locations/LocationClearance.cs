using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class LocationClearance
{
    // The Last Choosing runs last. Finish it before using any remaining zones.
    // Changing the first pass displaced other locations, including ports.
    internal static IEnumerator RetryShortfalls()
    {
        System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
        ZoneSystem zones = ZoneSystem.instance;
        foreach (ZoneSystem.ZoneLocation site in zones.m_locations)
        {
            float limit = site.m_prefabName switch
            {
                "MWL_MarbleCliffAltar1" or "MWL_MeadowsLighthouse1" => 3f,
                "MWL_Port2" or "MWL_RootRuins1" or "MWL_ForestRuin3" or
                "MWL_MistPond1" or "MWL_MountainCultShrine1" => 4f,
                "MWL_FulingStoneOpen1" or "MWL_FulingStoneOpen2" or "MWL_FulingTemple5" => 6f,
                "MWL_MeadowsSawmill1" or "MWL_MeadowsWall1" or
                "MWL_MeadowsTavern1" or "MWL_StoreHouseStone1" => 5f,
                _ => 0f
            };
            if (limit == 0 || !site.m_enable || zones.CountNrOfLocation(site) >= site.m_quantity) continue;

            float spacing = site.m_minDistanceFromSimilar;
            float terrain = site.m_maxTerrainDelta;
            bool priority = site.m_prioritized;
            try
            {
                // Other places in the same group leave too few gaps at 1024 m.
                site.m_minDistanceFromSimilar = site.m_prefabName switch
                {
                    "MWL_RootRuins1" or "MWL_FulingTemple5" => 768f,
                    "MWL_FulingStoneOpen1" or "MWL_FulingStoneOpen2" => 896f,
                    _ => spacing
                };
                site.m_maxTerrainDelta = limit;
                site.m_prioritized = true; // Use the larger attempt budget without changing placement order.
                IEnumerator retry = zones.GenerateLocationsTimeSliced(site, timer, new ZPackage());
                while (retry.MoveNext()) yield return retry.Current;
            }
            finally
            {
                site.m_minDistanceFromSimilar = spacing;
                site.m_maxTerrainDelta = terrain;
                site.m_prioritized = priority;
            }
        }
    }

    private static MethodBase TargetMethod() => AccessTools.EnumeratorMoveNext(
        AccessTools.Method(typeof(ZoneSystem), "GenerateLocationsTimeSliced",
            new[] { typeof(ZoneSystem.ZoneLocation), typeof(System.Diagnostics.Stopwatch), typeof(ZPackage) }));

    // The generator increments its count immediately after RegisterLocation.
    // On rejection, continue the point loop instead of counting a skipped site.
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> RetryBlockedPoint(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = new(instructions);
        MethodInfo register = AccessTools.Method(typeof(ZoneSystem), "RegisterLocation");
        int call = code.FindIndex(i => i.Calls(register));
        int exit = code.FindIndex(call + 1, i => i.opcode == OpCodes.Br || i.opcode == OpCodes.Br_S);
        if (call < 0 || exit < 0 || exit + 1 >= code.Count || code[exit + 1].labels.Count == 0)
        {
            Debug.LogError("MWL could not find the placement loop. Large locations can overlap.");
            return code;
        }

        Label retry = code[exit + 1].labels[0];
        code[call].opcode = OpCodes.Call;
        code[call].operand = AccessTools.Method(typeof(LocationClearance), nameof(TryRegister));
        code.Insert(call + 1, new CodeInstruction(OpCodes.Brfalse, retry));
        return code;
    }

    private static bool IsLarge(ZoneSystem.ZoneLocation site) =>
        site.m_exteriorRadius > ZoneSystem.c_ZoneSizeHalf && LocationDB.GetLocation(site.m_prefabName) != null;

    private static bool TryRegister(ZoneSystem zones, ZoneSystem.ZoneLocation location, Vector3 point, bool generated)
    {
        // A radius above 32 m reaches outside its zone. Check both placement orders.
        // With radii up to 64 m, only the nearest two rings of zones can intersect.
        bool large = IsLarge(location);
        Vector2s zone = ZoneSystem.GetZone(point);
        for (int x = zone.x - 2; x <= zone.x + 2; x++)
        for (int z = zone.y - 2; z <= zone.y + 2; z++)
        {
            if (!zones.m_locationInstances.TryGetValue(new Vector2s(x, z), out ZoneSystem.LocationInstance other)) continue;
            if (!large && !IsLarge(other.m_location)) continue;
            if (global::Utils.DistanceXZ(point, other.m_position) <
                location.m_exteriorRadius + other.m_location.m_exteriorRadius) return false;
        }
        zones.RegisterLocation(location, point, generated);
        return true;
    }
}

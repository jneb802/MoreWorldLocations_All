using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class LocationClearance
{
    // Finish Window Ring before using the remaining zones.
    // Changing the first pass displaced other locations, including ports.
    internal static IEnumerator RetryShortfalls()
    {
        System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
        ZoneSystem zones = ZoneSystem.instance;
        // Reserve the narrow coastal band before inland ruins use the same group.
        foreach (ZoneSystem.ZoneLocation site in zones.m_locations.OrderByDescending(s => s.m_prefabName == "MWL_RuinsTower8"))
        {
            // Retry crowded groups only in the zones left after the regular search.
            // Keep the first search, biome, altitude and approach checks intact.
            float spacing = site.m_minDistanceFromSimilar;
            float retrySpacing = site.m_prefabName switch
            {
                "MWL_Ruins3" => 192f,
                "MWL_RuinsCastle1" or "MWL_RuinsChurch2" => 320f,
                "MWL_RuinsArena3" or "MWL_MeadowsTavern1" or "MWL_MeadowsWall1" => 256f,
                "MWL_Port6" or "MWL_StoneShrine2" or "MWL_VikingSacrifice1" => 384f,
                "MWL_MassGrave1" or "MWL_MeadowsHouse2" or
                "MWL_ForestTower2" or "MWL_ForestTower4" or "MWL_ForestTower5" or
                "MWL_SmallHouse1" or "MWL_MeadowsRuin1" or "MWL_RootRuins1" or
                "MWL_ForestRuin3" or "MWL_MeadowsLighthouse1" or "MWL_MeadowsSawmill1" => 512f,
                "MWL_AbandonedHouse1" or "MWL_SwampHouse1" => 160f,
                "MWL_RuinsTower8" or "CD_Exterior1" => 256f,
                "MWL_FulingTemple5" or "MWL_FulingStoneOpen2" => 768f,
                "MWL_FulingStoneOpen1" or "MWL_FulingStoneHouse5" => 640f,
                _ => spacing
            };
            float? limit = site.m_prefabName switch
            {
                "MWL_MarbleCliffAltar1" or "MWL_MeadowsLighthouse1" => 3f,
                "MWL_Port2" or "MWL_RootRuins1" or "MWL_ForestRuin3" or
                "MWL_MistPond1" or "MWL_MountainCultShrine1" => 4f,
                "MWL_FulingStoneOpen1" or "MWL_FulingStoneOpen2" or "MWL_FulingTemple5" => 6f,
                "MWL_MeadowsSawmill1" or "MWL_MeadowsWall1" or
                "MWL_MeadowsTavern1" or "MWL_StoreHouseStone1" => 5f,
                _ when retrySpacing < spacing => site.m_maxTerrainDelta,
                _ => null
            };
            if (!limit.HasValue || !site.m_enable || zones.CountNrOfLocation(site) >= site.m_quantity) continue;

            float terrain = site.m_maxTerrainDelta;
            bool priority = site.m_prioritized;
            bool centerFirst = site.m_centerFirst;
            try
            {
                site.m_minDistanceFromSimilar = Mathf.Min(spacing, retrySpacing);
                site.m_maxTerrainDelta = limit.Value;
                site.m_prioritized = true; // Use the larger attempt budget without changing placement order.
                IEnumerator retry = zones.GenerateLocationsTimeSliced(site, timer, new ZPackage());
                while (retry.MoveNext()) yield return retry.Current;

                // The game restarts the same random sequence for each location.
                // Try its outward search for remaining mixed shore and inland zones.
                if (!centerFirst && site.m_prefabName is ("MWL_Port6" or "MWL_AbandonedHouse1" or "MWL_StoneShrine2" or
                    "MWL_MeadowsTavern1" or "MWL_MeadowsWall1" or "MWL_VikingSacrifice1" or "MWL_RuinsArena3")
                    && zones.CountNrOfLocation(site) < site.m_quantity)
                {
                    site.m_centerFirst = true;
                    retry = zones.GenerateLocationsTimeSliced(site, timer, new ZPackage());
                    while (retry.MoveNext()) yield return retry.Current;
                }
            }
            finally
            {
                site.m_minDistanceFromSimilar = spacing;
                site.m_maxTerrainDelta = terrain;
                site.m_prioritized = priority;
                site.m_centerFirst = centerFirst;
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

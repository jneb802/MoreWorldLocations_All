using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Managers;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class ChoosingSite
{
    internal const string Name = "MWL_LastChoosing1";
    private static bool choosing;
    internal static bool Available => AssetBundles.HasBundle("mwl_lastchoosing1");

    internal static void Register()
    {
        if (!Available || !AssetManager.Instance.GetSoftReference<GameObject>(Name).m_assetID.IsValid) return;
        LocationConfig config = new()
        {
            Biome = Heightmap.Biome.AshLands, Quantity = 3, Priotized = false, Group = Name,
            ExteriorRadius = 40, ClearArea = true, RandomRotation = false,
            MinAltitude = 3, MaxTerrainDelta = 20, MinDistanceFromSimilar = 150
        };
        Common.LocationManager.AddLocation(Name, config);
        // Upgrade World runs its own placement iterator for locations_add.
        System.Type distributor = AccessTools.TypeByName("UpgradeWorld.DistributeLocations");
        if (distributor != null && AccessTools.Method(distributor, "GenerateLocationsTimeSliced") is { } generate
            && generate.ReturnType == typeof(IEnumerator))
            new Harmony(Name).Patch(generate, postfix: new HarmonyMethod(typeof(ChoosingSite), nameof(Generate)));
    }

    // Vanilla sorts by priority, preserving order within each priority.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "ClearNonPlacedLocations")]
    private static void PlaceLast(ZoneSystem __instance)
    {
        List<ZoneSystem.ZoneLocation> locations = __instance.m_locations;
        int index = locations.FindIndex(l => l.m_prefabName == Name);
        if (index < 0) return;
        ZoneSystem.ZoneLocation ridge = locations[index];
        locations.RemoveAt(index);
        locations.Add(ridge);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "RegisterLocation")]
    private static void Loaded(ZoneSystem __instance, ZoneSystem.ZoneLocation location, Vector3 pos, bool generated)
    {
        if (generated && location.m_prefabName == Name) ChoosingServer.Track(__instance, pos);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
    private static void Spawned(ZoneSystem __instance, ZoneSystem.ZoneLocation location, Vector3 pos, ZoneSystem.SpawnMode mode)
    {
        if (mode != ZoneSystem.SpawnMode.Client && location.m_prefabName == Name)
            ChoosingServer.Track(__instance, pos);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "GenerateLocationsTimeSliced",
        new[] { typeof(ZoneSystem.ZoneLocation), typeof(System.Diagnostics.Stopwatch), typeof(ZPackage) })]
    private static IEnumerator Generate(IEnumerator __result, ZoneSystem.ZoneLocation location) =>
        location.m_prefabName == Name ? Grid(__result) : __result;

    private static IEnumerator Grid(IEnumerator __result)
    {
        while (true)
        {
            choosing = true;
            try { if (!__result.MoveNext()) yield break; }
            finally { choosing = false; }
            yield return __result.Current;
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "GetRandomPointInZone")]
    private static void Align(Vector2s zone, ref Vector3 __result)
    {
        if (choosing)
            __result = ZoneSystem.GetZonePos(zone) + new Vector3(Random.Range(-7, 8)*4, 0, Random.Range(-7, 8)*4);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
    private static void Check(ZoneSystem __instance, string group, Vector3 p, ref bool __result)
    {
        if (__result || group != Name) return;
        __result = p.x % 4 != 0 || p.z % 4 != 0 || !Suitable(p);
        if (__result) return;
        foreach (ZoneSystem.LocationInstance site in __instance.GetLocationList())
            if (global::Utils.DistanceXZ(site.m_position, p) < 40 + Mathf.Max(20, site.m_location.m_exteriorRadius))
            {
                __result = true;
                return;
            }
    }

    // Fit a plane to the same 81 samples as the lava survey. Limit both
    // overall grade and local variation about the plane.
    private static bool Suitable(Vector3 p)
    {
        WorldGenerator world = WorldGenerator.instance;
        if (world.GetHeight(p.x, p.z, out Color center) <= 33 || center.a <= .8f) return false;
        double sum = 0, squares = 0, dx = 0, dz = 0, xx = 0;
        int dry = 0;
        for (int x = -32; x <= 32; x += 8)
        for (int z = -32; z <= 32; z += 8)
        {
            float h = world.GetHeight(p.x+x, p.z+z, out Color mask);
            if (h <= 30 || world.GetBiome(p.x+x, p.z+z) != Heightmap.Biome.AshLands) return false;
            if (mask.a <= .5f && ++dry > 16) return false;
            sum += h;
            squares += h*h;
            dx += x*h;
            dz += z*h;
            xx += x*x;
        }
        double tilt = (dx*dx + dz*dz) / xx;
        return tilt <= .01 * xx && squares - sum*sum/81 - tilt <= 81*1.25*1.25;
    }
}

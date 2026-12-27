using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using More_World_Locations_AIO.Managers;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class ChoosingSite
{
    internal const string Name = "MWL_LastChoosing1";
    internal static readonly List<Vector3> Sites = new();
    private static bool generating, choosing;

    internal static void Register()
    {
        GameObject ridge = ZoneManager.Instance.CreateLocationContainer(
            AssetBundleManager.LoadAsset<GameObject>("mwl_lastchoosing1", Name)!);
        // Build 10 compatibility until the next bundle contains the revised mocks.
        foreach (Transform part in ridge.GetComponentsInChildren<Transform>(true))
        {
            Vector3 p = part.localPosition;
            if (part.name == "JVLmock_cliff_ashlands2" && p.sqrMagnitude < 144)
                part.name = "JVLmock_MWL_258_cliff_ashlands2";
            if (part.name.StartsWith("JVLmock_MWL_258_GraveStone"))
                part.localPosition = Vector3.ProjectOnPlane(p, Vector3.up).normalized * ChoosingState.Radius + Vector3.up * p.y;
        }
        LocationConfig config = new()
        {
            Biome = Heightmap.Biome.AshLands, Quantity = 3, Priotized = true, Group = Name,
            ExteriorRadius = 40, ClearArea = true, RandomRotation = false,
            MinAltitude = 3, MaxTerrainDelta = 20, MinDistanceFromSimilar = 150
        };
        ZoneManager.Instance.AddCustomLocation(new CustomLocation(ridge, true, config));
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "ClearNonPlacedLocations")]
    private static void Reserve(ZoneSystem __instance)
    {
        Sites.Clear();
        foreach (ZoneSystem.LocationInstance site in __instance.GetLocationList())
            if (site.m_location.m_prefabName == Name) Sites.Add(site.m_position);
        // All surveyed fields were occupied after ordinary Ashlands generation.
        List<ZoneSystem.ZoneLocation> locations = __instance.m_locations;
        int index = locations.FindIndex(l => l.m_prefabName == Name);
        if (index <= 0) return;
        ZoneSystem.ZoneLocation ridge = locations[index];
        locations.RemoveAt(index);
        locations.Insert(0, ridge);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "RegisterLocation")]
    private static void Track(ZoneSystem.ZoneLocation location, Vector3 pos)
    {
        if (location.m_prefabName == Name && !Sites.Contains(pos)) Sites.Add(pos);
    }

    // Scope the reservation to the generator. Never suppress normal zone loading.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "GenerateLocationsTimeSliced",
        new[] { typeof(ZoneSystem.ZoneLocation), typeof(System.Diagnostics.Stopwatch), typeof(ZPackage) })]
    private static IEnumerator Generate(IEnumerator __result, ZoneSystem.ZoneLocation location)
    {
        while (true)
        {
            generating = true;
            choosing = location.m_prefabName == Name;
            try { if (!__result.MoveNext()) yield break; }
            finally { generating = choosing = false; }
            yield return __result.Current;
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "IsZoneGenerated")]
    private static void ClearApproach(Vector2s zoneID, ref bool __result)
    {
        if (!generating || __result) return;
        Vector3 center = ZoneSystem.GetZonePos(zoneID);
        foreach (Vector3 site in Sites)
        {
            Vector3 d = site - center;
            float x = Mathf.Max(0, Mathf.Abs(d.x) - 32), z = Mathf.Max(0, Mathf.Abs(d.z) - 32);
            if (x*x + z*z < 100*100) __result = true;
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
        if (__result || group != Name || !choosing) return;
        __result = !Suitable(p);
        if (__result) return;
        foreach (ZoneSystem.LocationInstance site in __instance.GetLocationList())
            if (global::Utils.DistanceXZ(site.m_position, p) < 100) __result = true;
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

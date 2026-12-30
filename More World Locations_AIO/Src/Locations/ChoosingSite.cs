using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class ChoosingSite
{
    internal const string Name = "MWL_LastChoosing1";
    private static bool choosing;

    internal static MWLLocation Register()
    {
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
            new Harmony(Name).Patch(generate, postfix: new HarmonyMethod(typeof(ChoosingSite), nameof(Upgrade)));
        return new MWLLocation { Name = Name, Config = config };
    }

    // Upgrade World reads the location order before clearing unplaced sites.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "Start")]
    private static void Ready(ZoneSystem __instance) => OrderSearches(__instance);

    // Vanilla sorts by priority, preserving order within each priority.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "ClearNonPlacedLocations")]
    private static void OrderSearches(ZoneSystem __instance)
    {
        List<ZoneSystem.ZoneLocation> locations = __instance.m_locations;
        // Reserve scarce lava before searching for the dry ring.
        // Full Swamps left no zone for the sanctuary, so search for it first.
        int slot = 0;
        foreach (string name in new[] { "MWL_SwampSanctuary1", Name, "MWL_WindowRing1" })
        {
            int index = locations.FindIndex(l => l.m_prefabName == name);
            if (index < 0) continue;
            ZoneSystem.ZoneLocation site = locations[index];
            locations.RemoveAt(index);
            if (name == "MWL_WindowRing1") locations.Add(site);
            else locations.Insert(slot++, site);
        }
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
        location.m_prefabName == "MWL_WindowRing1" ? Finish(__result) :
        location.m_prefabName == "MWL_SwampSanctuary1" ? ReserveShrines(__result) :
        location.m_prefabName == Name ? Grid(__result, location, null) : __result;

    // Full Swamps can leave no zone for a shrine. Place three now. The others wait for their normal turn,
    // so that they do not take the zones of the towers.
    private static IEnumerator ReserveShrines(IEnumerator original)
    {
        while (original.MoveNext()) yield return original.Current;
        ZoneSystem zones = ZoneSystem.instance;
        ZoneSystem.ZoneLocation shrine = zones.m_locations.Find(l => l.m_prefabName == "MWL_SwampShrine1");
        if (shrine == null || !shrine.m_enable) yield break;
        int quantity = shrine.m_quantity;
        try
        {
            shrine.m_quantity = Mathf.Min(3, quantity);
            IEnumerator search = zones.GenerateLocationsTimeSliced(shrine, System.Diagnostics.Stopwatch.StartNew(), new ZPackage());
            while (search.MoveNext()) yield return search.Current;
        }
        finally { shrine.m_quantity = quantity; }
    }

    // Retry shortfalls only after the final ordinary search.
    private static IEnumerator Finish(IEnumerator original)
    {
        while (original.MoveNext()) yield return original.Current;
        yield return LocationClearance.RetryShortfalls();
    }

    private static IEnumerator Upgrade(IEnumerator __result, ZoneSystem.ZoneLocation location,
        System.Reflection.MethodBase __originalMethod, object[] __args)
    {
        if (location.m_prefabName != Name) return __result;
        // Newer versions pass the filtered zones directly. Older ones store them on the distributor.
        foreach (object arg in __args)
            if (arg is HashSet<Vector2s> allowed) return Grid(__result, location, allowed);
        HashSet<Vector2s> zones = AccessTools.Field(__originalMethod.DeclaringType, "AllowedZones")
            ?.GetValue(null) as HashSet<Vector2s> ?? new();
        return Grid(__result, location, zones);
    }

    private static IEnumerator Grid(IEnumerator __result, ZoneSystem.ZoneLocation location, HashSet<Vector2s>? allowed)
    {
        while (true)
        {
            choosing = true;
            try { if (!__result.MoveNext()) break; }
            finally { choosing = false; }
            yield return __result.Current;
        }
        IEnumerator search = Fill(location, allowed);
        while (search.MoveNext()) yield return search.Current;
    }

    private static float Clearance(ZoneSystem.LocationInstance site) =>
        site.m_location.m_prefabName == Name ? 150 : 40 + Mathf.Max(20, site.m_location.m_exteriorRadius);

    private static bool Clear(IEnumerable<ZoneSystem.LocationInstance> sites, Vector3 p)
    {
        foreach (ZoneSystem.LocationInstance site in sites)
            if (global::Utils.DistanceXZ(site.m_position, p) < Clearance(site)) return false;
        return true;
    }

    // Both generators finish their normal attempts first. Keep their sites and random state.
    private static IEnumerator Fill(ZoneSystem.ZoneLocation location, HashSet<Vector2s>? allowed)
    {
        ZoneSystem zones = ZoneSystem.instance;
        int count = zones.CountNrOfLocation(location);
        int target = Mathf.Min(3, location.m_quantity);
        if (count >= 2 || count >= target) yield break;

        WorldGenerator world = WorldGenerator.instance;
        float reach = 0;
        foreach (ZoneSystem.LocationInstance site in zones.GetLocationList())
            reach = Mathf.Max(reach, Clearance(site));
        // Each point and its neighbour can be up to half a zone from their zone centers.
        int range = Mathf.CeilToInt(reach / 64);
        List<ZoneSystem.LocationInstance> nearby = new();
        SortedDictionary<int, List<Vector3>> candidates = new();
        System.Diagnostics.Stopwatch slice = System.Diagnostics.Stopwatch.StartNew();
        // The Ashlands are south of the origin. Visit the same 4 m grid in a fixed order.
        for (int z = -157; z < 0; z++)
        for (int x = -157; x <= 157; x++)
        {
            if (slice.ElapsedMilliseconds >= 20)
            {
                yield return null;
                slice.Restart();
            }
            Vector2s id = new(x, z);
            if (allowed != null && !allowed.Contains(id)) continue;
            if (zones.m_locationInstances.ContainsKey(id) || zones.IsZoneGenerated(id)) continue;
            Vector3 center = ZoneSystem.GetZonePos(id);
            if (center.magnitude > 10040 || world.GetBiome(center) != Heightmap.Biome.AshLands ||
                (location.m_biomeArea & world.GetBiomeArea(center)) == 0) continue;

            // The farthest grid corner is less than 40 m from this center.
            nearby.Clear();
            for (int u = x - range; u <= x + range; u++)
            for (int v = z - range; v <= z + range; v++)
                if (zones.m_locationInstances.TryGetValue(new Vector2s(u, v), out ZoneSystem.LocationInstance site) &&
                    global::Utils.DistanceXZ(center, site.m_position) < 40 + Clearance(site))
                    nearby.Add(site);

            for (int i = -28; i <= 28; i += 4)
            for (int j = -28; j <= 28; j += 4)
            {
                Vector3 p = center + new Vector3(i, 0, j);
                if (p.magnitude > 10000 || !Clear(nearby, p) || world.GetBiome(p) != Heightmap.Biome.AshLands ||
                    !Suitable(p, 25, out int dry)) continue;
                p.y = world.GetHeight(p.x, p.z, out _);
                Random.State state = Random.state;
                try
                {
                    Random.InitState(world.GetSeed() ^ ((int)p.x << 16) ^ (int)p.z);
                    world.GetTerrainDelta(p, location.m_exteriorRadius, out float delta, out _);
                    if (delta > location.m_maxTerrainDelta) continue;
                }
                finally { Random.state = state; }
                if (!candidates.TryGetValue(dry, out List<Vector3> points))
                    candidates[dry] = points = new();
                points.Add(p);
            }
        }

        // Score once. Exhaust the ordinary limit before considering drier ground.
        bool extended = false;
        foreach (KeyValuePair<int, List<Vector3>> group in candidates)
        {
            if (!extended && group.Key > 16)
            {
                if (count >= 2) break;
                extended = true;
            }
            foreach (Vector3 p in group.Value)
            {
                Vector2s id = ZoneSystem.GetZone(p);
                if (zones.m_locationInstances.ContainsKey(id) || zones.IsZoneGenerated(id) ||
                    !Clear(zones.GetLocationList(), p)) continue;
                zones.RegisterLocation(location, p, false);
                if (++count >= target) yield break;
            }
        }
        if (count < 2) Debug.LogWarning($"The Last Choosing placed {count} of {target} sites after searching unused zones.");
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
        __result = p.x % 4 != 0 || p.z % 4 != 0 || !Suitable(p, 16, out _) ||
            !Clear(__instance.GetLocationList(), p);
    }

    // Keep the shared fort spacing. Only the Window Ring needs a dry approach.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
    private static void CheckRing(ZoneSystem __instance, SoftReferenceableAssets.AssetID assetID,
        string group, Vector3 p, bool maxGroup, ref bool __result)
    {
        if (__result || maxGroup || group != "Ashlands_Fort") return;
        ZoneSystem.ZoneLocation ring = __instance.GetLocation("MWL_WindowRing1".GetStableHashCode());
        if (ring == null || !ring.m_prefab.m_assetID.Equals(assetID)) return;

        // The Ring runs late, so check the footprints of previously placed sites.
        Vector2s zone = ZoneSystem.GetZone(p);
        for (int x = zone.x - 2; x <= zone.x + 2; x++)
        for (int z = zone.y - 2; z <= zone.y + 2; z++)
        {
            if (__instance.m_locationInstances.TryGetValue(new Vector2s(x, z), out ZoneSystem.LocationInstance site)
                && global::Utils.DistanceXZ(site.m_position, p) < 24 + site.m_location.m_exteriorRadius)
            {
                __result = true;
                return;
            }
        }

        // Cover the 24 m radius and the south approach with a one metre margin.
        for (int z = -25; z <= 25; z++)
        for (int x = -25; x <= 25; x++)
        {
            if (x*x + z*z > 625 && !(z < 0 && Mathf.Abs(x) <= 4)) continue;
            WorldGenerator.instance.GetHeight(p.x + x, p.z + z, out Color mask);
            if (mask.a <= .5f) continue;
            __result = true;
            return;
        }
    }

    // Fit a plane to the same 81 samples as the lava survey. Limit both
    // overall grade and local variation about the plane.
    private static bool Suitable(Vector3 p, int limit, out int dry)
    {
        dry = 0;
        WorldGenerator world = WorldGenerator.instance;
        if (world.GetHeight(p.x, p.z, out Color center) <= 33 || center.a <= .8f) return false;
        double sum = 0, squares = 0, dx = 0, dz = 0, xx = 0;
        for (int x = -32; x <= 32; x += 8)
        for (int z = -32; z <= 32; z += 8)
        {
            float h = world.GetHeight(p.x+x, p.z+z, out Color mask);
            if (h <= 30 || world.GetBiome(p.x+x, p.z+z) != Heightmap.Biome.AshLands) return false;
            if (mask.a <= .5f && ++dry > limit) return false;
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

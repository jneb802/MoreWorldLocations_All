using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class ChoosingSite
{
    internal const string Name = "MWL_LastChoosing1";
    // The game searches for these after all of our places. Few zones were left for them.
    private static readonly string[] GameSites =
    {
        "Crypt4", "FireHole", "Grave1", "Runestone_Boars", "Runestone_Mountains", "ShipSetting01", "SwampHut2", "SwampHut3", "SwampRuin1", "SwampRuin2", "WoodVillage1"
    };
    private static string? first;
    private static (ZoneSystem.ZoneLocation site, int quantity)? reduced;
    internal const string Standard = "MWL_LastStandard1";
    internal const float StandardAltitude = 8f;
    internal const string Talon = "MWL_SunderedTalon1";
    internal const string Widow = "MWL_WidowTree1";
    internal const int IslandSpacing = 512;
    private static bool choosing;

    private static bool UsesLavaGrid(string name) => name is Name or Standard or Talon or Widow;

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
        RestoreQuantity(); // Leaving a world stops its search, but our places stay in memory for the next world.
        List<ZoneSystem.ZoneLocation> locations = __instance.m_locations;
        // Keep the sanctuary first in the priority pass. Reserve lava before the dry ring.
        int slot = 0;
        foreach (string name in new[] { "MWL_SwampSanctuary1", Name, Talon, Widow, Standard,
                     "MWL_ShipThatStayed1", "MWL_TheBait1", "MWL_WindowRing1" })
        {
            int index = locations.FindIndex(l => l.m_prefabName == name);
            if (index < 0) continue;
            ZoneSystem.ZoneLocation ridge = locations[index];
            locations.RemoveAt(index);
            if (name == "MWL_WindowRing1") locations.Add(ridge);
            else locations.Insert(slot++, ridge);
        }
        // Expand World Data can list our places before the game's. Search for the bosses and crypts first,
        // because our first prioritized place also reserves zones for places without priority.
        int last = locations.FindLastIndex(l => l.m_prioritized && !CustomLocation.IsCustomLocation(l.m_prefabName));
        List<ZoneSystem.ZoneLocation> early = locations.FindAll(l => l.m_prioritized && l.m_prefabName != "MWL_SwampSanctuary1" &&
            LocationDB.GetLocation(l.m_prefabName) != null && locations.IndexOf(l) < last);
        locations.InsertRange(last + 1, early);
        foreach (ZoneSystem.ZoneLocation site in early) locations.Remove(site);
        first = locations.Find(l => l.m_prioritized && l.m_enable && l.m_quantity > 0 &&
            l.m_prefabName != "MWL_SwampSanctuary1" && LocationDB.GetLocation(l.m_prefabName) != null)?.m_prefabName;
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
        location.m_prefabName == first ? ReserveSites(__result) :
        location.m_prefabName == "MWL_WindowRing1" ? Finish(__result) :
        location.m_prefabName == "MWL_MountainDvergrShrine1" && location.m_quantity > 1 ?
            ShareMountains(__result) :
        UsesLavaGrid(location.m_prefabName) ? Grid(__result, location, null) : __result;

    private static IEnumerator ShareMountains(IEnumerator original)
    {
        // Search caps each shrine at one. This also prevents a nested reservation.
        foreach (ZoneSystem.ZoneLocation site in ZoneSystem.instance.m_locations)
        {
            if (!MountainBorder.Applies(site.m_prefabName) || site.m_quantity < 1) continue;
            IEnumerator search = Search(site, 1);
            while (search.MoveNext()) yield return search.Current;
        }
        while (original.MoveNext()) yield return original.Current;
    }

    // Before our first ordinary place, keep zones for the places that need them most:
    // three sites for each of our Swamp places, then three quarters of the game's scarce sites
    // and of every small place that is not ours.
    // Each place still gets its normal turn for the rest.
    private static IEnumerator ReserveSites(IEnumerator original)
    {
        first = null; // The searches below also go through Generate.
        List<ZoneSystem.ZoneLocation> locations = ZoneSystem.instance.m_locations;
        foreach (ZoneSystem.ZoneLocation site in locations.FindAll(l => l.m_biome == Heightmap.Biome.Swamp &&
            LocationDB.GetLocation(l.m_prefabName) != null))
        {
            IEnumerator search = Search(site, Mathf.Min(3, site.m_quantity));
            while (search.MoveNext()) yield return search.Current;
        }
        foreach (ZoneSystem.ZoneLocation site in locations.FindAll(l => System.Array.IndexOf(GameSites, l.m_prefabName) >= 0 ||
            !l.m_prioritized && l.m_quantity <= 10 && LocationDB.GetLocation(l.m_prefabName) == null))
        {
            IEnumerator search = Search(site, Mathf.CeilToInt(site.m_quantity * .75f));
            while (search.MoveNext()) yield return search.Current;
        }
        while (original.MoveNext()) yield return original.Current;
    }

    private static IEnumerator Search(ZoneSystem.ZoneLocation site, int count)
    {
        if (!site.m_enable || count <= 0) yield break;
        reduced = (site, site.m_quantity);
        try
        {
            site.m_quantity = count;
            IEnumerator search = ZoneSystem.instance.GenerateLocationsTimeSliced(site, System.Diagnostics.Stopwatch.StartNew(), new ZPackage());
            while (search.MoveNext()) yield return search.Current;
        }
        finally { RestoreQuantity(); }
    }

    private static void RestoreQuantity()
    {
        if (reduced is { } search) search.site.m_quantity = search.quantity;
        reduced = null;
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
        if (!UsesLavaGrid(location.m_prefabName)) return __result;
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

    private static float Clearance(ZoneSystem.LocationInstance site, string name) =>
        (name is Talon or Widow) && (site.m_location.m_prefabName is Talon or Widow) ? IslandSpacing :
        UsesLavaGrid(site.m_location.m_prefabName) ? 150 : 40 + Mathf.Max(20, site.m_location.m_exteriorRadius);

    private static bool Clear(IEnumerable<ZoneSystem.LocationInstance> sites, Vector3 p, string name)
    {
        foreach (ZoneSystem.LocationInstance site in sites)
            if (global::Utils.DistanceXZ(site.m_position, p) < Clearance(site, name)) return false;
        return true;
    }

    // Both generators finish their normal attempts first. Keep their sites and random state.
    private static IEnumerator Fill(ZoneSystem.ZoneLocation location, HashSet<Vector2s>? allowed)
    {
        ZoneSystem zones = ZoneSystem.instance;
        string name = location.m_prefabName;
        int count = zones.CountNrOfLocation(location);
        int target = Mathf.Min(3, location.m_quantity);
        if (count >= target || (count >= 2 && name != Standard)) yield break;

        WorldGenerator world = WorldGenerator.instance;
        float reach = 0;
        foreach (ZoneSystem.LocationInstance site in zones.GetLocationList())
            reach = Mathf.Max(reach, Clearance(site, name));
        // Each point and its neighbour can be up to half a zone from their zone centers.
        int range = Mathf.CeilToInt(reach / 64);
        List<ZoneSystem.LocationInstance> nearby = new();
        SortedDictionary<int, List<Vector3>> candidates = new();
        System.Diagnostics.Stopwatch slice = System.Diagnostics.Stopwatch.StartNew();
        // The Ashlands are south of the origin. Visit the same 4 m grid in a fixed order.
        float radius = SitePlacement.WorldRadius;
        int extent = Mathf.FloorToInt((radius + 40) / 64);
        for (int z = -extent; z < 0; z++)
        for (int x = -extent; x <= extent; x++)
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
            if (center.magnitude > radius + 40 || world.GetBiome(center) != Heightmap.Biome.AshLands ||
                (location.m_biomeArea & world.GetBiomeArea(center)) == 0) continue;

            // The farthest grid corner is less than 40 m from this center.
            nearby.Clear();
            for (int u = x - range; u <= x + range; u++)
            for (int v = z - range; v <= z + range; v++)
                if (zones.m_locationInstances.TryGetValue(new Vector2s(u, v), out ZoneSystem.LocationInstance site) &&
                    global::Utils.DistanceXZ(center, site.m_position) < 40 + Clearance(site, name))
                    nearby.Add(site);

            for (int i = -28; i <= 28; i += 4)
            for (int j = -28; j <= 28; j += 4)
            {
                Vector3 p = center + new Vector3(i, 0, j);
                if (p.magnitude > radius || !Clear(nearby, p, name) || world.GetBiome(p) != Heightmap.Biome.AshLands ||
                    !Suitable(p, name, name == Name ? 25 : 40, out int dry)) continue;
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
                if (count >= 2 && name != Standard) break;
                extended = true;
            }
            foreach (Vector3 p in group.Value)
            {
                Vector2s id = ZoneSystem.GetZone(p);
                if (zones.m_locationInstances.ContainsKey(id) || zones.IsZoneGenerated(id) ||
                    !Clear(zones.GetLocationList(), p, name) ||
                    (name == Standard && !StandardFits(p))) continue;
                zones.RegisterLocation(location, p, false);
                if (++count >= target) yield break;
            }
        }
        if (count < Mathf.Min(2, target)) Debug.LogWarning($"{location.m_prefabName} placed {count} of {target} sites after searching unused zones.");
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
        if (__result || !UsesLavaGrid(group)) return;
        __result = p.x % 4 != 0 || p.z % 4 != 0 || !Suitable(p, group, 16, out _) ||
            !Clear(__instance.GetLocationList(), p, group) ||
            (group == Standard && !StandardFits(p));
    }

    // Keep the shared fort spacing. The Window Ring needs a dry footprint.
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

    // The game checks the height that the biome of the point alone would give. At the edge of a biome it then
    // builds the ground as a mix of the biomes at the four corners of the zone, which can be deep water.
    // Test the built ground for our small Swamp places, because they can use the edge.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
    private static void CheckGround(ZoneSystem __instance, SoftReferenceableAssets.AssetID assetID,
        Vector3 p, bool maxGroup, ref bool __result)
    {
        if (__result || maxGroup || WorldGenerator.instance.GetBiome(p) != Heightmap.Biome.Swamp) return;
        ZoneSystem.ZoneLocation site = __instance.m_locations.Find(l => l.m_prefab.m_assetID.Equals(assetID));
        // A port needs deep water at its dock, so SitePlacement tests it with its own rule.
        if (site == null || site.m_biome != Heightmap.Biome.Swamp || site.m_exteriorRadius > 24 ||
            site.m_prefabName == "MWL_Port6" || LocationDB.GetLocation(site.m_prefabName) == null) return;

        float center = BuiltHeight(p), low = center, high = center;
        for (int i = 0; i < 8; i++)
        {
            float height = BuiltHeight(p + Quaternion.Euler(0, 45 * i, 0) * Vector3.forward * site.m_exteriorRadius);
            low = Mathf.Min(low, height);
            high = Mathf.Max(high, height);
        }
        __result = center - 30 < site.m_minAltitude || center - 30 > site.m_maxAltitude || high - low > site.m_maxTerrainDelta;
    }

    // The same mix as HeightmapBuilder.Build.
    internal static float BuiltHeight(Vector3 p)
    {
        WorldGenerator world = WorldGenerator.instance;
        Vector3 corner = ZoneSystem.GetZonePos(ZoneSystem.GetZone(p)) - new Vector3(32, 0, 32);
        float x = Mathf.SmoothStep(0, 1, (p.x - corner.x) / 64), z = Mathf.SmoothStep(0, 1, (p.z - corner.z) / 64);
        float Height(int right, int up) =>
            world.GetBiomeHeight(world.GetBiome(corner.x + 64 * right, corner.z + 64 * up), p.x, p.z, out _);
        return Mathf.Lerp(Mathf.Lerp(Height(0, 0), Height(1, 0), x), Mathf.Lerp(Height(0, 1), Height(1, 1), x), z);
    }

    // Fit a plane to the same 81 samples as the lava survey. Limit both
    // overall grade and local variation about the plane.
    private static bool Suitable(Vector3 p, string name, int limit, out int dry)
    {
        dry = 0;
        WorldGenerator world = WorldGenerator.instance;
        float minimum = name == Standard ? 30f + StandardAltitude : 33f;
        if (world.GetHeight(p.x, p.z, out Color center) <= minimum || center.a <= .8f) return false;
        // Fixed orientation. Sample the open bowl and its southern outlet before either density pass.
        if (name == Talon)
        {
            for (int z = -24; z <= 4; z += 4)
            for (int x = -4; x <= 4; x += 4)
            {
                if (world.GetHeight(p.x+x, p.z+z, out Color lava) <= 30 || lava.a <= .5f) return false;
            }
        }

        double sum = 0, squares = 0, dx = 0, dz = 0, xx = 0;
        for (int x = -32; x <= 32; x += 8)
        for (int z = -32; z <= 32; z += 8)
        {
            float h = world.GetHeight(p.x+x, p.z+z, out Color mask);
            if (h <= 30 || world.GetBiome(p.x+x, p.z+z) != Heightmap.Biome.AshLands) return false;
            if (mask.a <= .5f)
            {
                if (++dry > limit) return false;
            }
            sum += h;
            squares += h*h;
            dx += x*h;
            dz += z*h;
            xx += x*x;
        }
        // Keep a wet majority on every side even in the extended search.
        if (name == Widow)
        {
            for (int edge = 0; edge < 4; edge++)
            {
                int wet = 0;
                int offset = edge % 2 == 0 ? -32 : 32;
                for (int i = -32; i <= 32; i += 8)
                {
                    world.GetHeight(p.x + (edge < 2 ? offset : i), p.z + (edge < 2 ? i : offset), out Color lava);
                    if (lava.a > .5f) wet++;
                }
                if (wet < (limit > 25 ? 5 : 7)) return false;
            }
        }
        double tilt = (dx*dx + dz*dz) / xx;
        double grade = limit > 25 ? .15 : .10;
        double roughness = limit > 25 ? 1.65 : 1.25;
        if (tilt > grade * grade * xx || squares - sum*sum/81 - tilt > 81 * roughness * roughness)
            return false;
        return name is not (Talon or Widow) || HasShore(world, p);
    }

    // The last painted circle is centred at (-12,-26), radius 10.6.
    // Try the same cardinal turns during search and when the server creates the proxy.
    internal static bool StandardHeading(Vector3 p, out Quaternion heading)
    {
        WorldGenerator world = WorldGenerator.instance;
        for (int yaw = 0; yaw < 360; yaw += 90)
        {
            heading = Quaternion.Euler(0, yaw, 0);
            if (!StandardShore(world, p, heading)) continue;
            // Keep the original six lava samples under the fallen column in local space.
            bool wet = true;
            for (int x = 24; x <= 32 && wet; x += 8)
            for (int z = -8; z <= 8 && wet; z += 8)
            {
                Vector3 q = p + heading * new Vector3(x, 0, z);
                world.GetHeight(Mathf.Round(q.x), Mathf.Round(q.z), out Color mask);
                wet = mask.a > .5f;
            }
            if (wet) return true;
        }
        heading = Quaternion.identity;
        return false;
    }

    // The crest stands 7 m above the anchor. Keep at least 3 m of relief
    // over the average dry ground just outside the footprint.
    private static bool StandardFits(Vector3 p)
    {
        if (!StandardHeading(p, out _)) return false;
        WorldGenerator world = WorldGenerator.instance;
        float anchor = world.GetHeight(p.x, p.z, out _);
        float sum = 0;
        int count = 0;
        for (int i = 0; i < 24; i++)
        {
            Vector3 q = p + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * 50;
            float height = world.GetHeight(q.x, q.z, out Color mask);
            if (height <= 30 || mask.a > .5f) continue;
            sum += height;
            count++;
        }
        return count > 0 && sum <= (anchor + 4) * count;
    }

    private static bool StandardShore(WorldGenerator world, Vector3 p, Quaternion heading)
    {
        for (int x = -13; x <= -11; x++)
        {
            float previous = 0;
            for (int z = -35; z >= -41; z--)
            {
                Vector3 q = p + heading * new Vector3(x, 0, z);
                float h = world.GetHeight(Mathf.Round(q.x), Mathf.Round(q.z), out Color mask);
                if (h <= 30 || mask.a > .5f || (z < -35 && Mathf.Abs(h - previous) > .45f)) return false;
                previous = h;
            }
        }
        // The ramp blends into unmodified land at 8 m from its last centre.
        // Check the transition too, so a dry strip below a cliff cannot pass.
        float ramp = world.GetHeight(p.x, p.z, out _) + .32f;
        float last = ramp;
        for (int z = -29; z >= -35; z--)
        {
            Vector3 q = p + heading * new Vector3(-12, 0, z);
            float h = world.GetHeight(Mathf.Round(q.x), Mathf.Round(q.z), out _);
            float blended = Mathf.Lerp(ramp, h, (-29 - z) / 5f);
            if (Mathf.Abs(blended - last) > .45f) return false;
            last = blended;
        }
        return true;
    }

    // The two prefabs clear a path to the south-west. Test the natural ground at its outer end.
    private static bool HasShore(WorldGenerator world, Vector3 p)
    {
        float center = world.GetHeight(p.x, p.z, out _);
        // The last round patch levels through Z -33. Require a dry landing
        // inside the clear area, without demanding a straight path beyond it.
        for (int x = -13; x <= -11; x++)
        {
            float previous = center + .18f;
            for (int z = -34; z >= -37; z--)
            {
                float h = world.GetHeight(p.x + x, p.z + z, out Color mask);
                if (h <= 30 || Mathf.Abs(h - center) >= 1.5f) return false;
                if (z <= -35 && mask.a > .5f) return false;
                // The 4.2 m smoothing radius blends the last steps into the shore.
                int distanceSquared = (x + 12) * (x + 12) + (z + 32) * (z + 32);
                h = distanceSquared <= 4 ? center + .18f :
                    Mathf.Lerp(center + .18f, h, distanceSquared / (4.2f * 4.2f));
                if (Mathf.Abs(h - previous) > .45f) return false;
                previous = h;
            }
        }
        return true;
    }
}

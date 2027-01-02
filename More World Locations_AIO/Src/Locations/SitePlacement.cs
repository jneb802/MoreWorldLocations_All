using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class SitePlacement
{
    internal const string Fishery = "MWL_DrownedFishery1";
    internal const string Ferry = "MWL_LastFerry1";
    internal const string CinderCut = "MWL_CinderCut1";
    internal const string Vinefall = "MWL_VinefallLanding1";
    internal const string Cave = "MWL_CrystalCave2";

    internal const string Wardens = "MWL_TwinWardens1";

    // Expand World Size scales the polar biomes with radius, independently of terrain stretch.
    internal static float WorldRadius =>
        BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue("expand_world_size", out BepInEx.PluginInfo plugin) &&
        plugin.Instance?.GetType().Assembly.GetType("ExpandWorldSize.Configuration")?
            .GetProperty("WorldRadius")?.GetValue(null) is float radius && radius > 0 ? radius : 10000f;

    private static HashSet<Vector3>? rejectedTowers;

    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "GenerateLocationsTimeSliced",
        new[] { typeof(ZoneSystem.ZoneLocation), typeof(System.Diagnostics.Stopwatch), typeof(ZPackage) })]
    private static IEnumerator PlaceCoast(IEnumerator __result, ZoneSystem.ZoneLocation location)
    {
        string name = location.m_prefabName;
        float limit = name switch
        {
            Wardens => 9900f,
            CinderCut or Vinefall => 9600f,
            "MWL_Port5" => 9100f,
            _ => 0f
        };
        if (limit == 0f) return __result;
        // A loading screen can already have scaled the distance. Preserve custom settings.
        float original = location.m_maxDistance;
        float scaled = original == limit ? limit * WorldRadius / 10000f : original;
        return Search();

        IEnumerator Search()
        {
            location.m_maxDistance = scaled;
            if (name == Wardens) rejectedTowers = new();
            try
            {
                while (__result.MoveNext()) yield return __result.Current;
            }
            finally
            {
                location.m_maxDistance = original;
                rejectedTowers = null;
            }
        }
    }

    // Distances are in local metres. Straight piers face -Z. The two tower
    // exits follow opposite Z directions and turn towards +X after 32 m.
    private sealed class Coast
    {
        public int BankX, BankZ = 18, Offset, Start, Length = 240, HalfWidth = 4;
        public float Low = 30.3f, High = 36, Lava = 0.2f, Depth = 2.5f, SeaDepth = 5;
        public int[] Directions = { -1 };
        public int Bend;
        public int End => Start + Length;
        public int Center(int distance) => Bend == 0 ? Offset : Mathf.Max(0, distance - Bend);
    }

    private static readonly Coast Landing = new() { BankX = -4, Offset = 5, Start = 34 };
    private static readonly Coast Cut = new() { BankX = 11, Offset = 2, Start = 51 };
    private static readonly Coast Towers = new()
    {
        BankX = -24, BankZ = -16, Low = 30.15f, High = 35, Lava = 0.1f,
        Start = 66, Length = 180, HalfWidth = 12, Bend = 32, Directions = new[] { -1, 1 }
    };

    private static readonly Coast Trap = new()
    {
        BankZ = 17, Start = 23, Low = 30.05f, High = 31.25f, Depth = 2.1f, SeaDepth = 3
    };

    private static Coast? Profile(string name) => name switch
    {
        Vinefall => Landing,
        CinderCut => Cut,
        Fishery => Trap,
        Wardens => Towers,
        _ => null
    };

    // Vanilla checks separation after biome, altitude and terrain delta.
    // Reject here so the generator retries without counting a skipped location.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
    private static void CheckSite(ZoneSystem __instance, SoftReferenceableAssets.AssetID assetID, Vector3 p, bool maxGroup, ref bool __result)
    {
        if (__result || maxGroup) return;
        string name = SoftReferenceableAssets.Runtime.GetAssetName(assetID);
        if (name == null) return;
        if (MountainBorder.Applies(name) && !MountainBorder.Surrounded(p))
        {
            __result = true;
            return;
        }
        int dockRadius = name == Fishery ? 21 : 0;
        // Two locations of radius <= 32 m already fit their separate zones.
        if (dockRadius > 0 || (__instance.m_locationsByHash.TryGetValue(name.GetStableHashCode(), out ZoneSystem.ZoneLocation current)
                               && current.m_exteriorRadius > ZoneSystem.c_ZoneSizeHalf))
        {
            float radius = dockRadius > 0 ? dockRadius : __instance.m_locationsByHash[name.GetStableHashCode()].m_exteriorRadius;
            Vector2s zone = ZoneSystem.GetZone(p);
            for (int x = zone.x - 2; x <= zone.x + 2; ++x)
            for (int z = zone.y - 2; z <= zone.y + 2; ++z)
            {
                if (!__instance.m_locationInstances.TryGetValue(new Vector2s(x, z), out ZoneSystem.LocationInstance site)) continue;
                if (dockRadius == 0 && site.m_location.m_prefabName != Fishery) continue;
                if (global::Utils.DistanceXZ(p, site.m_position) >= radius + site.m_location.m_exteriorRadius) continue;
                __result = true;
                return;
            }
        }

        if (name == "MWL_CharredTower1")
        {
            // Only reject new candidates. Never rotate a tower from a saved site.
            __result = !TowerLanding(p);
            return;
        }
        if (p.z < -6200 && name.StartsWith("Charred", System.StringComparison.Ordinal))
        {
            // Only submerged ruins block the straight piers. Both bends
            // also need protection against towers above the water.
            bool ruins = p.y < 30 && name.StartsWith("CharredRuins", System.StringComparison.Ordinal);
            __result = NearChannel(__instance, p, ruins, null);
            return;
        }
        if (name is "MWL_ShipThatStayed1" or "MWL_TheBait1")
        {
            __result = !FitsGround(name, p);
            return;
        }
        if (!UsesRule(name)) return;
        // At radius 32 every attempt in a zone uses the same point and terrain.
        if (name == Wardens && rejectedTowers?.Contains(p) == true)
        {
            __result = true;
            return;
        }
        Coast? coast = Profile(name);
        __result = ((coast != null || IsPort(name)) && TooCloseToHarbour(__instance, p, coast == null)) ||
                   !FindHeading(name, p, out Quaternion heading) ||
                   (coast != null && !ChannelFree(__instance, p, heading, coast)) ||
                   (IsPort(name) && !PortFitsGround(__instance, name, p, heading));
        if (__result && name == Wardens) rejectedTowers?.Add(p);
    }

    // The tower levels the first 18 m and stops smoothing at 24 m.
    // Its lowest stair is outside both that circle and the 20 m placement sample.
    private static bool TowerLanding(Vector3 p)
    {
        float center = ChoosingSite.BuiltHeight(p);
        for (int side = -1; side <= 1; side++)
        {
            float previous = center;
            for (int x = 27; x <= 32; x++)
            {
                Vector3 q = p + new Vector3(x, 0, side - Mathf.Round(x * .38f));
                WorldGenerator.instance.GetHeight(q.x, q.z, out Color mask);
                if (mask.a > .5f) return false;
                float height = ChoosingSite.BuiltHeight(q);
                if (height <= 30 || Mathf.Abs(height - previous) > .45f ||
                    Mathf.Abs(height - center) > .3f + Mathf.Max(0, x - 29) * .2f) return false;
                previous = height;
            }
        }
        return true;
    }

    private static bool FitsGround(string name, Vector3 p)
    {
        WorldGenerator world = WorldGenerator.instance;
        MWLLocation definition = LocationDB.GetLocation(name);
        int radius = Mathf.CeilToInt(definition.Config.ExteriorRadius);
        float height = world.GetHeight(p.x, p.z, out _);
        bool pool = name == "MWL_TheBait1";
        // A swamp can occupy only part of a zone. Check the pool rim as well as the interior.
        if (pool)
        {
            for (int i = 0; i < 48; ++i)
            {
                float angle = i * Mathf.PI / 24;
                if (world.GetBiome(p.x + radius * Mathf.Cos(angle), p.z + radius * Mathf.Sin(angle)) != definition.Config.Biome)
                    return false;
            }
        }
        for (int x = -radius; x <= radius; x += 3)
        for (int z = -radius; z <= radius; z += 3)
        {
            if (x*x + z*z > radius*radius) continue;
            if (world.GetBiome(p.x+x, p.z+z) != definition.Config.Biome) return false;
            float y = world.GetHeight(p.x+x, p.z+z, out _);
            if (pool)
            {
                if (Mathf.Abs(y - 30) > 3.5f) return false;
            }
            else if (y < 30.5f || Mathf.Abs(y - height) > 6)
                return false;
        }
        if (name != "MWL_ShipThatStayed1") return true;
        // Leave a dry approach south of the open gunwale and sea beyond the mast.
        for (int z = -16; z <= -4; z += 4)
            if (world.GetHeight(p.x, p.z+z, out _) < 30.5f) return false;
        for (int z = 24; z <= 96; z += 8)
            if (world.GetHeight(p.x, p.z+z, out _) < 30) return true;
        return false;
    }

    // A shared group would also apply the larger same-type distances.
    // Search only the zones that intersect the bounding box of the circle.
    private static bool TooCloseToHarbour(ZoneSystem zones, Vector3 p, bool placingPort)
    {
        const float distance = 200f;
        Vector3 extent = new Vector3(distance, 0, distance);
        Vector2s min = ZoneSystem.GetZone(p - extent);
        Vector2s max = ZoneSystem.GetZone(p + extent);
        for (int x = min.x; x <= max.x; ++x)
        for (int z = min.y; z <= max.y; ++z)
        {
            if (!zones.m_locationInstances.TryGetValue(new Vector2s(x, z), out ZoneSystem.LocationInstance site)) continue;
            string other = site.m_location.m_prefabName;
            if (Profile(other) == null && (placingPort || !IsPort(other))) continue;
            Vector3 delta = site.m_position - p;
            if (delta.x * delta.x + delta.z * delta.z < distance * distance) return true;
        }
        return false;
    }

    // ZoneSystem.ClearArea is private in the game assembly.
    private static void AddArea(IList areas, Vector3 center, float radius)
    {
        System.Type area = areas.GetType().GetGenericArguments()[0];
        areas.Add(System.Activator.CreateInstance(area, center, radius));
    }

    // Use the same path for existing locations, later ruin rolls and vegetation.
    private static bool InBend(Vector3 origin, Quaternion heading, Vector3 point, float margin, IList? areas)
    {
        foreach (int side in Towers.Directions)
        for (int d = 28; d <= 252; d += 8)
        {
            Vector3 center = origin + heading * new Vector3(Towers.Center(d), 0, side * d);
            float radius = d >= 228 ? 32 : 17;
            if (Mathf.Abs(point.x - center.x) > radius + margin || Mathf.Abs(point.z - center.z) > radius + margin) continue;
            if (areas == null) return true;
            AddArea(areas, center, radius);
        }
        return false;
    }

    // A rotated bend can reach 335 m from the towers, plus clearance.
    private const int ChannelZones = 6;

    private static bool ChannelFree(ZoneSystem zones, Vector3 origin, Quaternion heading, Coast coast)
    {
        if (coast == Towers)
        {
            for (int x = -ChannelZones; x <= ChannelZones; ++x)
            for (int z = -ChannelZones; z <= ChannelZones; ++z)
            {
                Vector3 center = origin + new Vector3(x * 64, 0, z * 64);
                if (zones.m_locationInstances.TryGetValue(ZoneSystem.GetZone(center), out ZoneSystem.LocationInstance site) &&
                    InBend(origin, heading, site.m_position, site.m_location.m_exteriorRadius, null)) return false;
            }
            return true;
        }
        Quaternion inverse = Quaternion.Inverse(heading);
        for (int i = 1; i <= 4; ++i)
        {
            Vector3 center = origin + heading * new Vector3(0, 0, -64 * i);
            if (!zones.m_locationInstances.TryGetValue(ZoneSystem.GetZone(center), out ZoneSystem.LocationInstance site)) continue;
            Vector3 offset = inverse * (site.m_position - origin);
            float margin = i == 4 ? 24 : 10;
            if (Mathf.Abs(offset.x - coast.Offset) < site.m_location.m_exteriorRadius + margin) return false;
        }
        return true;
    }

    private static WorldGenerator? channelWorld;
    private static readonly Dictionary<Vector3, Quaternion> Headings = new();

    private static bool NearChannel(ZoneSystem zones, Vector3 point, bool includePiers, IList? areas)
    {
        if (channelWorld != WorldGenerator.instance)
        {
            Headings.Clear();
            channelWorld = WorldGenerator.instance;
        }
        Vector3 center = ZoneSystem.GetZonePos(ZoneSystem.GetZone(point));
        for (int x = -ChannelZones; x <= ChannelZones; ++x)
        for (int z = -ChannelZones; z <= ChannelZones; ++z)
        {
            Vector3 neighbour = center + new Vector3(x * 64, 0, z * 64);
            if (!zones.m_locationInstances.TryGetValue(ZoneSystem.GetZone(neighbour), out ZoneSystem.LocationInstance site)) continue;
            string name = site.m_location.m_prefabName;
            Coast? coast = Profile(name);
            if (coast == null || (coast != Towers && !includePiers)) continue;
            if (!Headings.TryGetValue(site.m_position, out Quaternion heading))
            {
                if (!FindHeading(name, site.m_position, out heading)) continue;
                Headings[site.m_position] = heading;
            }
            if (coast == Towers)
            {
                if (InBend(site.m_position, heading, point, 32, areas)) return true;
                continue;
            }

            // Only the four zones directly in front of each pier.
            int zone = Mathf.Abs(x) + Mathf.Abs(z);
            if (zone < 1 || zone > 4 || (x != 0 && z != 0) ||
                Vector3.Dot(heading * Vector3.forward, new Vector3(x, 0, z)) < 0.99f * zone) continue;
            if (areas == null)
            {
                float offset = (Quaternion.Inverse(heading) * (point - center)).x;
                if (Mathf.Abs(offset - coast.Offset) < (zone == 4 ? 36 : 26)) return true;
                continue;
            }
            for (int d = -24; d <= 24; d += 16)
                AddArea(areas, center + heading * new Vector3(coast.Offset, 0, d), zone == 4 ? 24f : 14f);
        }
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
    private static void ClearApproach(ZoneSystem __instance, Vector3 zoneCenterPos, Vector2s zoneID, IList clearAreas)
    {
        if (zoneCenterPos.z <= -6200) NearChannel(__instance, zoneCenterPos, true, clearAreas);

        // Rock groups from adjacent zones can reach into the quarry.
        if (zoneID.y > -96) return;
        for (int x = -2; x <= 2; ++x)
        for (int z = -2; z <= 2; ++z)
        {
            if (x == 0 && z == 0) continue;
            Vector2s neighbour = new Vector2s(zoneID.x + x, zoneID.y + z);
            if (!__instance.m_locationInstances.TryGetValue(neighbour, out ZoneSystem.LocationInstance site) ||
                site.m_location.m_prefabName != CinderCut || !site.m_location.m_clearArea) continue;
            AddArea(clearAreas, site.m_position, site.m_location.m_exteriorRadius);
        }
    }

    // The proxy carries this rotation to clients. Never rotate it again.
    [HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
    private static void OrientSite(ZoneSystem.ZoneLocation location, Vector3 pos,
        ZoneSystem.SpawnMode mode, ref Quaternion rot)
    {
        if (mode != ZoneSystem.SpawnMode.Client && UsesRule(location.m_prefabName) &&
            FindHeading(location.m_prefabName, pos, out Quaternion heading))
            rot = heading;
        else if (mode != ZoneSystem.SpawnMode.Client && location.m_prefabName == ChoosingSite.Standard &&
                 ChoosingSite.StandardHeading(pos, out Quaternion shore))
            rot = shore;
    }

    // Local landing edge (X, Z) and distance to the back of each building, in metres.
    private static readonly (float X, float Z, float Back)[] Ports =
    {
        (4, 7, 8), (0, 19, 6), (-3, 35, 9), (0, 17, 10), (0, 14, 12),
        (0, 27, 14), (1, 11, 9), (-5, 6, 13)
    };

    private static bool UsesRule(string name) =>
        name == Ferry || name == Cave || Profile(name) != null || IsPort(name);

    private static bool IsPort(string name) =>
        name is { Length: 9 } && name.StartsWith("MWL_Port", System.StringComparison.Ordinal) &&
        name[8] >= '1' && name[8] <= '8';

    // The heading comes from the computed heights, also in existing worlds.
    // Repeat the port's test on the ground that the game builds.
    private static bool PortFitsGround(ZoneSystem zones, string name, Vector3 p, Quaternion heading)
    {
        ZoneSystem.ZoneLocation port = zones.GetLocation(name.GetStableHashCode());
        float ground = ChoosingSite.BuiltHeight(p) - 30;
        return (port.m_snapToWater || (ground >= port.m_minAltitude && ground <= port.m_maxAltitude)) &&
            ScorePort(WorldGenerator.instance, p, heading, name[8] - '1', true) > 0;
    }

    // Sheets of shore ice, 25 m in radius, grow on Deep North ground less than 20 m under water.
    // A way that stays over such ground is closed. The game takes the biome of the nearest zone corner.
    private static bool ShoreIce(Vector3 end, Vector3 ahead, Vector3 side)
    {
        int ice = 0;
        for (int d = 0; d <= 96; d += 8)
        for (int w = -24; w <= 24; w += 8)
        {
            Vector3 p = end + ahead * d + side * w;
            Vector3 corner = ZoneSystem.GetZonePos(ZoneSystem.GetZone(p + new Vector3(32, 0, 32))) - new Vector3(32, 0, 32);
            if (WorldGenerator.instance.GetBiome(corner) == Heightmap.Biome.DeepNorth && ChoosingSite.BuiltHeight(p) > 10) ice++;
        }
        return ice > 30; // Of 91 points. Measured in the game: open ways had 0 to 23 (one 49), closed ways 54 or more.
    }

    private static float ScorePort(WorldGenerator world, Vector3 origin, Quaternion rotation, int index, bool built = false)
    {
        (float x, float z, float back) = Ports[index];
        Vector3 offset = rotation * new Vector3(x, 0, z);
        Vector3 ahead = offset.normalized;
        Vector3 side = new Vector3(-ahead.z, 0, ahead.x);
        Vector3 end = origin + offset;
        float Depth(Vector3 point) => 30f - (built ? ChoosingSite.BuiltHeight(point) : world.GetHeight(point.x, point.z));

        float depth = Depth(end);
        // The short landings at ports 1 and 8 can stop just short of deep water.
        // Prefer a deep edge. Otherwise require a wet edge and deep water within 6 m.
        if (depth < 2.1f)
        {
            if ((index != 0 && index != 7) || depth < 0.5f ||
                Depth(end + ahead * 3) < 0.5f || Depth(end + ahead * 6) < 2.1f) return 0;
            end += ahead * 6;
        }
        Vector3 land = origin - ahead * back;
        // Ports 7 and 8 stand at sea level on their own levelled ground. Shallow shores there are full of ice.
        if (built && index >= 6)
        {
            if (ShoreIce(end, ahead, side)) return 0;
        }
        else if (Depth(land) >= -0.1f || Depth(land + side * 4) >= -0.1f ||
            Depth(land - side * 4) >= -0.1f) return 0;

        // Follow a straight approach to open water. Reject a blocked channel or a small pool.
        // Keep a shallow landing below any passing deep landing in the ranking.
        float clearance = depth < 2.1f ? depth * 0.5f : depth;
        for (int d = 4; d <= 256; d += d < 40 ? 4 : 8)
        {
            Vector3 center = end + ahead * d;
            float middle = Depth(center);
            if (middle < 2) return 0;
            float width = d < 40 ? 4 : 6;
            float left = Depth(center - side * width);
            float right = Depth(center + side * width);
            if (left < 2 || right < 2) return 0;
            clearance = Mathf.Min(clearance, Mathf.Min(middle, Mathf.Min(left, right)));
        }
        // Require a broad, deep patch beyond the shore.
        for (int d = 128; d <= 192; d += 16)
        for (int w = -32; w <= 32; w += 16)
            if (Depth(end + ahead * d + side * w) < 5) return 0;

        return clearance;
    }

    private static float ScoreCoast(Coast coast, WorldGenerator world, Vector3 origin, Quaternion rotation, float seaLimit)
    {
        float Height(float x, float z)
        {
            Vector3 p = origin + rotation * new Vector3(x, 0, z);
            // HeightmapBuilder blends the biomes of the four zone corners.
            float u = Mathf.Floor((p.x + 32) / 64) * 64 - 32;
            float v = Mathf.Floor((p.z + 32) / 64) * 64 - 32;
            float HeightAt(float a, float b) =>
                world.GetBiomeHeight(world.GetBiome(a, b), p.x, p.z, out _);
            float t = Mathf.SmoothStep(0, 1, (p.x - u) / 64);
            return Mathf.Lerp(Mathf.Lerp(HeightAt(u, v), HeightAt(u + 64, v), t),
                Mathf.Lerp(HeightAt(u, v + 64), HeightAt(u + 64, v + 64), t),
                Mathf.SmoothStep(0, 1, (p.z - v) / 64));
        }

        Vector3 back = origin + rotation * new Vector3(coast.BankX, 0, coast.BankZ);
        float bank = world.GetHeight(back.x, back.z, out Color lava);
        if (bank < coast.Low || bank > coast.High) return 0;
        // Outside Ashlands this channel can be opaque even on ordinary soil.
        if (world.GetBiome(back.x, back.z) == Heightmap.Biome.AshLands && lava.a > coast.Lava) return 0;
        if (coast == Towers)
        {
            if (Height(16, 10) > 29.8f) return 0;
            float shore = Height(coast.BankX, coast.BankZ);
            if (shore < coast.Low || shore > 33) return 0;
        }
        else if (Height(coast.Offset, -coast.Start) > 27) return 0;

        if (coast == Trap)
        {
            float At(float x, float z) => Height(-x, 14 - z);
            for (int x = -1; x <= 1; x++)
                if (At(x, -3) is < 30.05f or > 31.25f || At(x, 0) > 31.25f) return 0;
            if (At(-4.9f, 7) > 29.3f) return 0;
            for (int z = 1; z <= 31; z += 2)
            for (int x = -8; x <= 8; x += 2)
                if (At(x, z) is < 24.5f or > 31.25f) return 0;
        }

        float clearance = 30;
        foreach (int side in coast.Directions)
        {
            for (int d = coast.Start; d <= coast.End; d += 2)
            {
                int center = coast.Center(d);
                for (int x = center - coast.HalfWidth; x <= center + coast.HalfWidth; x += 2)
                {
                    float depth = 30 - Height(x, side * d);
                    if (depth < coast.Depth) return 0;
                    clearance = Mathf.Min(clearance, depth);
                }
            }

            // Check a 48 m square of open sea. Only the bends extend
            // beyond the last channel sample and need a map edge check.
            int end = coast.End;
            int sea = coast == Towers ? end : end - 24;
            int mouth = coast.Center(end);
            for (int d = sea - 24; d <= sea + 24; d += 8)
            for (int x = mouth - 24; x <= mouth + 24; x += 8)
            {
                if (coast == Towers)
                {
                    Vector3 edge = origin + rotation * new Vector3(x, 0, side * d);
                    if (edge.x * edge.x + edge.z * edge.z > seaLimit * seaLimit) return 0;
                }
                if (Height(x, side * d) > 30 - coast.SeaDepth) return 0;
            }
        }
        return clearance;
    }

    // Use world heights at both stages so zone loading order and random terrain
    // samples do not change the heading.
    private static bool FindHeading(string name, Vector3 origin, out Quaternion heading)
    {
        WorldGenerator world = WorldGenerator.instance;
        Coast? coast = Profile(name);
        int port = name.StartsWith("MWL_Port", System.StringComparison.Ordinal) ? name[8] - '1' : -1;
        float start = port < 0 ? world.GetHeight(origin.x, origin.z) : 0;
        float seaLimit = coast == Towers ? WorldRadius * 0.96f : 0f;
        float best = 0f;
        heading = Quaternion.identity;
        for (int i = 0; i < 16; ++i)
        {
            // Keep every valid cardinal heading. The fishery and both curved exits
            // support intermediate angles when all four cardinal checks fail.
            float angle = i * 22.5f;
            if (coast != null)
            {
                if (i == 4 && (best > 0 || (coast != Towers && coast != Trap))) break;
                angle = (i % 4) * 90f + (i / 4) * 22.5f;
            }
            Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
            float Drop(float x, float z)
            {
                Vector3 point = origin + rotation * new Vector3(x, 0f, z);
                return start - world.GetHeight(point.x, point.z);
            }

            float score;
            if (port >= 0)
            {
                score = ScorePort(world, origin, rotation, port);
                if (score <= best) continue;
            }
            else if (coast != null)
            {
                score = ScoreCoast(coast, world, origin, rotation, seaLimit);
                if (score <= best) continue;
            }
            else if (name == Ferry)
            {
                if (Mathf.Abs(Drop(0, 4)) > 1.25f || Drop(0, 24) < 8f)
                    continue;

                bool valid = true;
                for (int side = -1; side <= 1 && valid; ++side)
                {
                    float x = side * 3.5f;
                    valid = Mathf.Abs(Drop(side * 2, 0)) <= 0.5f &&
                            Mathf.Abs(Drop(x, 5)) <= 1.5f &&
                            Drop(x, 10) >= -1f && Drop(x, 15) >= 1f &&
                            Drop(x, 21) >= 6f && Drop(x, 25) >= 9f;
                }

                if (!valid) continue;
                score = Mathf.Min(Drop(-3.5f, 24), Drop(3.5f, 24));
                if (score < 7f || score <= best) continue;
            }
            else
            {
                // The entrance looks along local -Z, with rising ground behind it.
                // Quarter turns only: the interior is as wide as the zone.
                // A front that falls more than about 3 m leaves a bank that players cannot climb.
                if (i % 4 != 0 || Mathf.Abs(Drop(0, -7)) > 1.5f || Drop(0, -14) < -1f || Drop(0, -14) > 3f)
                    continue;

                float rise = float.MaxValue;
                bool valid = true;
                for (int side = -1; side <= 1 && valid; ++side)
                {
                    float back = -Drop(side * 7, 12);
                    valid = Mathf.Abs(Drop(side * 6, -2)) <= 2.5f && Drop(side * 4, -12) <= 2.5f && back >= 2.5f && back <= 12f;
                    rise = Mathf.Min(rise, back);
                }

                if (!valid) continue;
                score = rise;
                if (score <= best) continue;
            }
            best = score;
            heading = rotation;
        }
        return best > 0f;
    }
}

using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class SitePlacement
{
    internal const string Ferry = "MWL_LastFerry1";
    internal const string CinderCut = "MWL_CinderCut1";
    internal const string Vinefall = "MWL_VinefallLanding1";
    internal const string Cave = "MWL_CrystalCave2";

    private sealed class Coast
    {
        public int BankX, Offset, Start;
    }

    private static readonly Coast Landing = new() { BankX = -4, Offset = 5, Start = 34 };
    private static readonly Coast Cut = new() { BankX = 11, Offset = 2, Start = 51 };

    private static Coast Profile(string name) => name switch
    {
        Vinefall => Landing,
        CinderCut => Cut,
        _ => null
    };

    // Vanilla checks separation after biome, altitude and terrain delta.
    // Reject here so the generator retries without counting a skipped location.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
    private static void CheckSite(ZoneSystem __instance, SoftReferenceableAssets.AssetID assetID, Vector3 p, bool maxGroup, ref bool __result)
    {
        if (__result || maxGroup) return;
        string name = SoftReferenceableAssets.Runtime.GetAssetName(assetID);
        // Sunken Charred ruins are generated after priority locations. Let
        // vanilla retry a ruin if its footprint would block an existing pier.
        if (p.z < -6200 && p.y < 30 && name != null &&
            name.StartsWith("CharredRuins", System.StringComparison.Ordinal))
        {
            Vector3 center = ZoneSystem.GetZonePos(ZoneSystem.GetZone(p));
            __result = Approach(__instance, center, out Quaternion rotation, out int zone, out Coast coast) &&
                       Mathf.Abs((Quaternion.Inverse(rotation) * (p - center)).x - coast.Offset) < (zone == 4 ? 36 : 26);
            return;
        }
        if (name == null || !UsesRule(name)) return;
        __result = !FindHeading(name, p, out Quaternion heading) ||
                   (Profile(name) != null && !ChannelFree(__instance, p, heading, Profile(name)));
    }

    // A level seabed can still have a tower in the next zone. Reject the
    // landing instead of moving the tower. Do not change heading at spawn.
    private static bool ChannelFree(ZoneSystem zones, Vector3 origin, Quaternion heading, Coast coast)
    {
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

    private static bool Approach(ZoneSystem zones, Vector3 zoneCenterPos, out Quaternion heading, out int zone, out Coast coast)
    {
        heading = Quaternion.identity;
        zone = 0;
        coast = null;
        for (int i = 1; i <= 4; ++i)
        for (int side = 0; side < 4; ++side)
        {
            Vector3 direction = Quaternion.Euler(0, side * 90, 0) * Vector3.forward;
            Vector3 center = zoneCenterPos + direction * (64 * i);
            if (!zones.m_locationInstances.TryGetValue(ZoneSystem.GetZone(center), out ZoneSystem.LocationInstance site) ||
                (coast = Profile(site.m_location.m_prefabName)) == null || !FindHeading(site.m_location.m_prefabName, site.m_position, out heading) ||
                Vector3.Dot(heading * Vector3.forward, direction) < 0.99f) continue;
            zone = i;
            return true;
        }
        return false;
    }

    // Vanilla clears only the home zone. Keep new spires off the approach
    // even when the player loads these sea zones first.
    [HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
    private static void ClearApproach(ZoneSystem __instance, Vector3 zoneCenterPos, List<ZoneSystem.ClearArea> clearAreas)
    {
        if (zoneCenterPos.z > -6200 || !Approach(__instance, zoneCenterPos, out Quaternion heading, out int zone, out Coast coast)) return;
        for (int d = -24; d <= 24; d += 16)
        {
            Vector3 point = zoneCenterPos + heading * new Vector3(coast.Offset, 0, d);
            clearAreas.Add(new ZoneSystem.ClearArea(point, zone == 4 ? 24f : 14f));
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
    }

    // Local landing edge (X, Z) and distance to the back of each building, in metres.
    private static readonly (float X, float Z, float Back)[] Ports =
    {
        (4, 7, 8), (0, 19, 6), (-3, 35, 9), (0, 17, 10), (0, 14, 12),
        (0, 27, 14), (1, 11, 9), (-5, 6, 13)
    };

    private static bool UsesRule(string name) =>
        name == Ferry || name == Cave || Profile(name) != null ||
        (name is { Length: 9 } && name.StartsWith("MWL_Port", System.StringComparison.Ordinal) &&
         name[8] >= '1' && name[8] <= '8');

    private static float ScorePort(WorldGenerator world, Vector3 origin, Quaternion rotation, int index)
    {
        (float x, float z, float back) = Ports[index];
        Vector3 offset = rotation * new Vector3(x, 0, z);
        Vector3 ahead = offset.normalized;
        Vector3 side = new Vector3(-ahead.z, 0, ahead.x);
        Vector3 end = origin + offset;
        float Depth(Vector3 point) => 30f - world.GetHeight(point.x, point.z);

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
        if (Depth(land) >= -0.1f || Depth(land + side * 4) >= -0.1f ||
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

    // Vanilla clears only the zone being generated. Ashlands trees have group
    // radii up to 50 m and rocks up to 80 m. The latter can reach 128 m from
    // their zone centre. Respect the quarry clearing for those groups too.
    [HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
    private static void ClearQuarry(ZoneSystem __instance, Vector2s zoneID, List<ZoneSystem.ClearArea> clearAreas)
    {
        if (zoneID.y > -96) return;
        for (int x = -2; x <= 2; ++x)
        for (int z = -2; z <= 2; ++z)
        {
            if (x == 0 && z == 0) continue;
            Vector2s neighbour = new Vector2s(zoneID.x + x, zoneID.y + z);
            if (!__instance.m_locationInstances.TryGetValue(neighbour, out ZoneSystem.LocationInstance site) ||
                site.m_location.m_prefabName != CinderCut || !site.m_location.m_clearArea) continue;
            clearAreas.Add(new ZoneSystem.ClearArea(site.m_position, site.m_location.m_exteriorRadius));
        }
    }

    // The pier faces -Z. Start at the edge of the graded harbour.
    private static float ScoreCoast(Coast coast, WorldGenerator world, Vector3 origin, Quaternion rotation)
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

        Vector3 back = origin + rotation * new Vector3(coast.BankX, 0, 18);
        float bank = world.GetHeight(back.x, back.z, out Color lava);
        if (bank < 30.3f || bank > 36 || lava.a > 0.2f || Height(coast.Offset, -coast.Start) > 27) return 0;

        float clearance = 30;
        for (int d = coast.Start; d <= coast.Start + 240; d += 2)
        for (int x = coast.Offset - 4; x <= coast.Offset + 4; x += 2)
        {
            float depth = 30 - Height(x, -d);
            if (depth < 2.5f) return 0;
            clearance = Mathf.Min(clearance, depth);
        }
        for (int d = coast.Start + 192; d <= coast.Start + 240; d += 8)
        for (int x = coast.Offset - 24; x <= coast.Offset + 24; x += 8)
            if (Height(x, -d) > 25) return 0;
        return clearance;
    }

    // Use world heights at both stages so zone loading order and random terrain
    // samples do not change the heading.
    private static bool FindHeading(string name, Vector3 origin, out Quaternion heading)
    {
        WorldGenerator world = WorldGenerator.instance;
        int port = name.StartsWith("MWL_Port", System.StringComparison.Ordinal) ? name[8] - '1' : -1;
        float start = port < 0 ? world.GetHeight(origin.x, origin.z) : 0;
        float best = 0f;
        heading = Quaternion.identity;
        for (int i = 0; i < 16; ++i)
        {
            Quaternion rotation = Quaternion.Euler(0f, i * 22.5f, 0f);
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
            else if (Profile(name) != null)
            {
                if (i % 4 != 0) continue;
                score = ScoreCoast(Profile(name), world, origin, rotation);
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

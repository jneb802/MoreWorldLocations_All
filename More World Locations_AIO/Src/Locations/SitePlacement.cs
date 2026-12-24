using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class SitePlacement
{
    internal const string Perch = "MWL_EggThievesPerch1";
    internal const string Ferry = "MWL_LastFerry1";
    internal const string Cave = "MWL_CrystalCave2";

    // Vanilla checks separation after biome, altitude and terrain delta.
    // Reject here so the generator retries without counting a skipped location.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
    private static void CheckSite(SoftReferenceableAssets.AssetID assetID, string group, Vector3 p, bool maxGroup, ref bool __result)
    {
        if (__result || maxGroup) return;
        if (group == "MWL_Ports")
            group = SoftReferenceableAssets.Runtime.GetAssetName(assetID);

        if (UsesRule(group))
            __result = !FindHeading(group, p, out _);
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
        (0, 27, 14), (1, 11, 9), (-5, 6, 13), (1, 14, 13)
    };

    private static bool UsesRule(string name) =>
        name == Ferry || name == Perch || name == Cave ||
        (name is { Length: 9 } && name.StartsWith("MWL_Port", System.StringComparison.Ordinal) &&
         name[8] >= '1' && name[8] <= '9');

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

    // Origin at the stair foot or bridge head. Use world heights at both stages so zone
    // loading order and the random terrain samples do not change the heading.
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
            else if (name == Cave)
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
            else
            {
                // Local +Z runs from the grounded bridge head to the spire.
                if (Drop(0, 12) < 5f || Mathf.Abs(Drop(0, -2)) > 1.25f)
                    continue;

                bool valid = true;
                for (int side = -1; side <= 1 && valid; ++side)
                {
                    float baseDrop = Drop(side * 3 - 2, 23);
                    valid = Mathf.Abs(Drop(side * 1.25f, 0)) <= 0.45f &&
                            Drop(side, 3) >= 0f && Drop(side, 7) >= 2f &&
                            Drop(side * 5, 15) >= 5f &&
                            baseDrop >= 9f && baseDrop <= 34f;
                }

                if (!valid) continue;
                score = Mathf.Min(Drop(-4, 20), Drop(5, 20));
                if (score <= best) continue;
            }
            best = score;
            heading = rotation;
        }
        return best > 0f;
    }
}

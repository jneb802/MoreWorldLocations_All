using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class CliffPlacement
{
    internal const string Perch = "MWL_EggThievesPerch1";
    internal const string Ferry = "MWL_LastFerry1";
    internal const string Cave = "MWL_CrystalCave2";

    // Vanilla checks separation after biome, altitude and terrain delta.
    // Reject here so the generator retries without counting a skipped location.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
    private static void CheckSite(string group, Vector3 p, bool maxGroup, ref bool __result)
    {
        if (!__result && !maxGroup && (group == Ferry || group == Perch || group == Cave))
            __result = !FindHeading(group, p, out _);
    }

    // The proxy carries this rotation to clients. Never rotate it again.
    [HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
    private static void FaceDrop(ZoneSystem.ZoneLocation location, Vector3 pos,
        ZoneSystem.SpawnMode mode, ref Quaternion rot)
    {
        if (mode != ZoneSystem.SpawnMode.Client && (location.m_prefabName == Ferry || location.m_prefabName == Perch || location.m_prefabName == Cave) &&
            FindHeading(location.m_prefabName, pos, out Quaternion heading))
            rot = heading;
    }

    // Origin at the stair foot or bridge head. Use world heights at both stages so zone
    // loading order and the random terrain samples do not change the heading.
    private static bool FindHeading(string name, Vector3 origin, out Quaternion heading)
    {
        WorldGenerator world = WorldGenerator.instance;
        float start = world.GetHeight(origin.x, origin.z);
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
            if (name == Ferry)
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

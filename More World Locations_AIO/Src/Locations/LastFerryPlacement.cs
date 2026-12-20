using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class LastFerryPlacement
{
    internal const string Name = "MWL_LastFerry1";

    // Vanilla checks separation after biome, altitude and terrain delta.
    // Reject here so the generator retries without counting a skipped location.
    [HarmonyPostfix, HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
    private static void CheckSite(string group, Vector3 p, bool maxGroup, ref bool __result)
    {
        if (!__result && !maxGroup && group == Name)
            __result = !FindHeading(p, out _);
    }

    // The proxy carries this rotation to clients. Never rotate it again.
    [HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
    private static void FaceDrop(ZoneSystem.ZoneLocation location, Vector3 pos,
        ZoneSystem.SpawnMode mode, ref Quaternion rot)
    {
        if (mode != ZoneSystem.SpawnMode.Client && location.m_prefabName == Name &&
            FindHeading(pos, out Quaternion heading))
            rot = heading;
    }

    // Origin at the stair foot. Use world heights at both stages so zone
    // loading order and the random terrain samples do not change the heading.
    private static bool FindHeading(Vector3 origin, out Quaternion heading)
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
            float score = Mathf.Min(Drop(-3.5f, 24), Drop(3.5f, 24));
            if (score < 7f || score <= best) continue;
            best = score;
            heading = rotation;
        }
        return best > 0f;
    }
}

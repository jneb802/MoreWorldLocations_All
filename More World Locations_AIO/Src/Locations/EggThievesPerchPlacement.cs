using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class EggThievesPerchPlacement
{
    internal const string Name = "MWL_EggThievesPerch1";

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

    // Origin at the bridge head. Use world heights at both stages so zone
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
            float score = Mathf.Min(Drop(-4, 20), Drop(5, 20));
            if (score <= best) continue;
            best = score;
            heading = rotation;
        }
        return best > 0f;
    }
}

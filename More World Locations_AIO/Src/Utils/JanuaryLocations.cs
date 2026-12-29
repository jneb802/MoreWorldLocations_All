using System;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace More_World_Locations_AIO.Utils;

[HarmonyPatch]
internal static class JanuaryLocations
{
    private const string Summit = "MWL_WidowSummit";

    internal static void Register()
    {
        PrefabManager manager = PrefabManager.Instance;
        GameObject tree = manager.CreateClonedPrefab(Summit, "AshlandsTree6_big");
        manager.AddPrefab(new CustomPrefab(tree, false));
    }

    // Cinder rain can also arrive as an ownerless ranged fire hit.
    private static bool Weather(HitData hit) => hit.m_hitType == HitData.HitType.CinderFire ||
        (hit.m_hitType == HitData.HitType.EnemyHit && hit.m_ranged && !hit.HaveAttacker() && hit.m_damage.m_fire > 0);

    [HarmonyPrefix, HarmonyPatch(typeof(TreeBase), "Damage")]
    private static bool ProtectSummit(TreeBase __instance, HitData __0) =>
        !Weather(__0) || !__instance.name.StartsWith(Summit, StringComparison.Ordinal);
}

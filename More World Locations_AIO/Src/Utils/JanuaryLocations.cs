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
        GameObject rail = manager.CreateClonedPrefab("MWL_Gunwale", "Rock_7");
        Material snow = manager.GetPrefab("rock3_mountain").GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
        foreach (MeshRenderer renderer in rail.GetComponentsInChildren<MeshRenderer>(true))
            renderer.sharedMaterial = snow;
        manager.AddPrefab(new CustomPrefab(rail, false));

        GameObject catchItem = Prefabs.AddPickableItemPrefab("MWL_HungFish", "Pickable_Item");
        PickableItem fish = catchItem.GetComponent<PickableItem>();
        fish.m_itemPrefab = PrefabManager.Instance.GetPrefab("Fish2").GetComponent<ItemDrop>();
        fish.m_stack = 1;

        GameObject box = PrefabManager.Instance.CreateClonedPrefab("MWL_FishTrap", "piece_chest_wood");
        box.GetComponent<Container>().m_name = "Fisher’s antidote";
        box.GetComponent<Container>().m_defaultItems = new DropTable
        {
            m_dropMin = 1, m_dropMax = 1, m_dropChance = 1,
            m_drops = new()
            {
                new DropTable.DropData
                {
                    m_item = manager.GetPrefab("MeadPoisonResist"), m_stackMin = 2, m_stackMax = 2, m_weight = 1, m_dontScale = true
                }
            }
        };
        PrefabManager.Instance.AddPrefab(new CustomPrefab(box, false));
    }

    // Cinder rain can also arrive as an ownerless ranged fire hit.
    private static bool Weather(HitData hit) => hit.m_hitType == HitData.HitType.CinderFire ||
        (hit.m_hitType == HitData.HitType.EnemyHit && hit.m_ranged && !hit.HaveAttacker() && hit.m_damage.m_fire > 0);

    [HarmonyPrefix, HarmonyPatch(typeof(TreeBase), "Damage")]
    private static bool ProtectSummit(TreeBase __instance, HitData __0) =>
        !Weather(__0) || !__instance.name.StartsWith(Summit, StringComparison.Ordinal);
}

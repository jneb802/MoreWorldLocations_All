using System;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace More_World_Locations_AIO.Utils;

[HarmonyPatch]
internal static class JanuaryLocations
{
    internal static void Register()
    {
        PrefabManager manager = PrefabManager.Instance;
        GameObject Copy(string name, string source)
        {
            GameObject copy = manager.CreateClonedPrefab(name, source);
            manager.AddPrefab(new CustomPrefab(copy, false));
            return copy;
        }

        // These settings must also apply when the network object loads without its location.
        // The stock stone chest is burnable. Only the Breach copy stands in cinder rain.
        Copy("MWL_TreasureChest_Breach", "TreasureChest_ashland_stone").GetComponent<WearNTear>().m_burnable = false;
        Copy("MWL_Breach_Wall", "Ashlands_Ruins_Wall_4x6");
        Copy("MWL_Breach_Broken", "Ashlands_Ruins_Wall_Broken3_4x6");
        Copy("MWL_Breach_Rock", "cliff_ashlands2");
        // A stock cart attracts the guard before a player enters the site.
        Copy("MWL_StrandedCart", "Cart").GetComponent<Piece>().m_targetNonPlayerBuilt = false;
        Material snow = manager.GetPrefab("rock3_mountain").GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
        GameObject cap = Copy("MWL_WedgedRock", "Rock_3");
        StaticPhysics physics = cap.GetComponent<StaticPhysics>();
        physics.m_checkSolids = true;
        physics.m_fallCheckRadius = .75f;
        foreach (GameObject rock in new[] { cap, Copy("MWL_Gunwale", "Rock_7") })
        foreach (MeshRenderer renderer in rock.GetComponentsInChildren<MeshRenderer>(true))
            renderer.sharedMaterial = snow;

        // The inverted rock has its pivot at the top. Its lower end is buried.
        Copy("MWL_BrokenTooth", "Rock_7").GetComponent<StaticPhysics>().m_fall = false;
        GameObject growth = Copy("MWL_BasinGrowth", "BlobTar");
        MonsterAI ai = growth.GetComponent<MonsterAI>();
        ai.m_sleeping = true;
        ai.m_wakeupRange = 0;
        ai.m_noiseWakeup = false;
        CreatureSpawner basin = Copy("MWL_Spawner_BasinGrowth", "Spawner_BlobTar").GetComponent<CreatureSpawner>();
        basin.m_creaturePrefab = growth;
        basin.m_wakeUpAnimation = false;
    }

    // Cinder rain also hits as an ownerless fire projectile with blunt damage.
    // Keep attacks by players and creatures, even with fire weapons.
    private static bool Weather(HitData hit) => hit.m_hitType == HitData.HitType.CinderFire ||
        (hit.m_hitType == HitData.HitType.EnemyHit && hit.m_ranged && !hit.HaveAttacker() && hit.m_damage.m_fire > 0);

    [HarmonyPrefix, HarmonyPatch(typeof(Destructible), "Damage")]
    private static bool ProtectStone(Destructible __instance, HitData __0) =>
        !Weather(__0) || !__instance.name.StartsWith("MWL_Breach_", StringComparison.Ordinal);

    [HarmonyPrefix, HarmonyPatch(typeof(WearNTear), "Damage")]
    private static bool ProtectRuins(WearNTear __instance, HitData __0) =>
        !Weather(__0) || (!__instance.name.StartsWith("MWL_Breach_", StringComparison.Ordinal) &&
                          !__instance.name.StartsWith("MWL_TreasureChest_Breach", StringComparison.Ordinal));

    [HarmonyPostfix, HarmonyPatch(typeof(Pickable), "RPC_SetPicked")]
    private static void Picked(Pickable __instance, bool picked)
    {
        if (picked && __instance.name.StartsWith("Pickable_Tar", StringComparison.Ordinal))
            WakeGrowth(__instance.transform.position);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(TerrainComp), "DoOperation")]
    private static void Dug(Vector3 pos, TerrainOp.Settings modifier)
    {
        if (modifier.m_raise && modifier.m_raiseDelta < 0) WakeGrowth(pos);
    }

    private static void WakeGrowth(Vector3 point)
    {
        foreach (Character creature in Character.GetAllCharacters())
        {
            if ((creature.transform.position - point).sqrMagnitude > 18 * 18 ||
                !creature.name.StartsWith("MWL_BasinGrowth", StringComparison.Ordinal) ||
                !creature.m_nview.IsOwner() || creature.GetBaseAI() is not MonsterAI ai || !ai.IsSleeping()) continue;
            ai.Wakeup();
            ai.SetAlerted(true);
            ai.SetTarget(Player.GetClosestPlayer(point, 10));
        }
    }

    internal static Action<GameObject>? OnResolved(string name, Heightmap.Biome biome)
    {
        if (name is not ("MWL_WalkTheBreach1" or "MWL_ShipThatStayed1" or "MWL_TheBait1" or
            "MWL_OneStoneLeft1" or "MWL_MissingTooth1")) return null;

        return location =>
        {
            foreach (CreatureSpawner spawn in location.GetComponentsInChildren<CreatureSpawner>(true))
            {
                spawn.m_minLevel = 1;
                spawn.m_maxLevel = 1;
                spawn.m_respawnTimeMinuts = 0;
                spawn.m_spawnAtDay = spawn.m_spawnAtNight = true;
            }

            // Deep North has no MWL table. Keep the village chest used by Sail Shelter.
            if (biome == Heightmap.Biome.DeepNorth) return;
            foreach (Container chest in location.GetComponentsInChildren<Container>(true))
                if (chest.name.Contains("TreasureChest_"))
                    chest.m_defaultItems = LootDB.GetLootTable(biome);
        };
    }
}

using System;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace More_World_Locations_AIO.Utils;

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
        ai.m_noiseWakeup = true;
        CreatureSpawner basin = Copy("MWL_Spawner_BasinGrowth", "Spawner_BlobTar").GetComponent<CreatureSpawner>();
        basin.m_creaturePrefab = growth;
        basin.m_wakeUpAnimation = false;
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
                if (chest.name.StartsWith("TreasureChest_", StringComparison.Ordinal))
                    chest.m_defaultItems = LootDB.GetLootTable(biome);
        };
    }
}

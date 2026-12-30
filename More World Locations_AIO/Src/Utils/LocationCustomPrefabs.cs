using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using More_World_Locations_AIO.Dungeons.Packs;
using UnityEngine;

namespace More_World_Locations_AIO.Utils;

public partial class LocationCustomPrefabs
{
    // The game has no spawner for a Greyling. The Meadows locations use this copy of the Greydwarf spawner.
    public static void AddGreylingSpawnerPrefab()
    {
        GameObject greyling = PrefabManager.Instance.GetPrefab("Greyling");
        GameObject spawner = PrefabManager.Instance.CreateClonedPrefab("MWL_Spawner_Greyling", "Spawner_Greydwarf");
        if (greyling == null || spawner == null)
        {
            Debug.LogWarning("LocationCustomPrefabs: Could not create MWL_Spawner_Greyling");
            return;
        }

        spawner.GetComponent<CreatureSpawner>().m_creaturePrefab = greyling;
        PrefabManager.Instance.AddPrefab(new CustomPrefab(spawner, false));
    }

    // The game has no spawner for a Deer. Stag's Spring uses this copy of the Boar spawner.
    // The location prefab holds only the mock JVLmock_MWL_Spawner_Deer, so no network object comes from the bundle.
    public static void AddDeerSpawnerPrefab()
    {
        GameObject deer = PrefabManager.Instance.GetPrefab("Deer");
        GameObject spawner = PrefabManager.Instance.CreateClonedPrefab("MWL_Spawner_Deer", "Spawner_Boar");
        if (deer == null || spawner == null)
        {
            Debug.LogWarning("LocationCustomPrefabs: Could not create MWL_Spawner_Deer");
            return;
        }

        spawner.GetComponent<CreatureSpawner>().m_creaturePrefab = deer;
        PrefabManager.Instance.AddPrefab(new CustomPrefab(spawner, false));
    }

    public static void AddMarbleJail1Prefabs()
    {
        // Create a custom key cloned from CryptKey.
        GameObject key = Prefabs.AddKeyPrefab("MWL_MarbleJail1_Key", "CryptKey");
        if (key == null) return;
        
        ItemDrop keyItemDrop = key.GetComponent<ItemDrop>();
        keyItemDrop.m_itemData.m_shared.m_name = "$mwl_marblejail1_key";
        keyItemDrop.m_itemData.m_shared.m_description = "$mwl_marblejail1_key_desc";
        
        // Create a locked door that requires the custom key.
        GameObject door = Prefabs.AddDoorPrefab("MWL_MarbleJail1_iron_grate", "iron_grate");
        if (door != null)
        {
            door.GetComponent<Door>().m_keyItem = keyItemDrop;
        }
        
        // Create a pickable that gives the key.
        GameObject pickableItem = Prefabs.AddPickableItemPrefab("MWL_MarbleJail1_Pickable1", "Pickable_Item");
        if (pickableItem != null)
        {
            PickableItem pickable = pickableItem.GetComponent<PickableItem>();
            pickable.m_itemPrefab = keyItemDrop;
            pickable.m_stack = 1;
        }
        
        // Create a runestone with custom text and no map pin.
        GameObject runestone = Prefabs.AddRuneStonePrefab("MWL_MarbleJail1_Runestone1", "RuneStone_Mistlands_bosshint");
        if (runestone != null)
        {
            RuneStone rs = runestone.GetComponent<RuneStone>();
            rs.m_name = "$mwl_marblejail1_runestone";
            rs.m_text = "$mwl_marblejail1_runestone_text";
            
            // Remove map pin functionality.
            rs.m_pinName = "";
            rs.m_pinType = Minimap.PinType.None;
            rs.m_locationName = "";
        }
        
    }

    public static void AddMarbleCliffAltar1Prefabs()
    {
        // Clone the altar crystal that drops a key fragment when destroyed.
        // We add SpawnOnDestruction to also spawn a Gjall when the player breaks it.
        GameObject altarPrefab = PrefabManager.Instance.CreateClonedPrefab(
            "MWL_MarbleCliffAtlar1_blackmarble_altar_crystal", 
            "blackmarble_altar_crystal");
        
        if (altarPrefab == null)
        {
            Debug.LogWarning("LocationCustomPrefabs: Could not clone black_marble_altar_crystal");
            return;
        }
        
        // Add the spawn-on-destruction component to spawn creatures when destroyed.
        SpawnOnDestruction spawner = altarPrefab.AddComponent<SpawnOnDestruction>();
        spawner.creaturePrefabNames = new List<string> { "Gjall" };
        spawner.spawnOffset = new Vector3(0f, 20f, -10f);
        spawner.spawnCount = 2;
        spawner.creatureLevel = 3;
        spawner.spawnVfxPrefabName = "vfx_offering";         // Spawns once at altar
        spawner.spawnSfxPrefabName = "sfx_offering"; // Spawns once at altar
        spawner.creatureSfxPrefabName = "sfx_gjall_idle_vocals";                   // Spawns per creature
        
        // Register the prefab so it can be used in locations.
        CustomPrefab customPrefab = new CustomPrefab(altarPrefab, false);
        PrefabManager.Instance.AddPrefab(customPrefab);

        // Create a runestone with custom text and no map pin.
        GameObject runestone = Prefabs.AddRuneStonePrefab("MWL_MarbleCliffAltar1_Runestone1", "RuneStone_Mistlands_bosshint");
        if (runestone != null)
        {
            RuneStone rs = runestone.GetComponent<RuneStone>();
            rs.m_name = "$mwl_marblecliffaltar1_runestone";
            rs.m_text = "$mwl_marblecliffaltar1_runestone_text";
            
            // Remove map pin functionality.
            rs.m_pinName = "";
            rs.m_pinType = Minimap.PinType.None;
            rs.m_locationName = "";
        }
        
    }

    public static void AddStagSpringRunestonePrefab()
    {
        GameObject runestone = Prefabs.AddRuneStonePrefab("MWL_StagSpring1_Runestone1", "RuneStone_Meadows");
        if (runestone == null) return;

        // StaticPhysics would move the stone down to the terrain below the interior.
        if (runestone.TryGetComponent(out StaticPhysics physics))
            Object.DestroyImmediate(physics);

        RuneStone rs = runestone.GetComponent<RuneStone>();
        rs.m_pinName = "";
        rs.m_pinType = Minimap.PinType.None;
        rs.m_locationName = "";
    }

    // StaticPhysics looks for terrain even on an elevated deck or inside a cave.
    // Each name gets a copy "MWL_<name>" that stays in place. A location uses the mock JVLmock_MWL_<name>.
    private static readonly string[] InteriorCopies = { "Pickable_Flint", "Pickable_Mushroom", "Pickable_Dandelion", "Beech_Stub", "Bush01",
        "MineRock_Tin", "Pickable_Tin", "Pickable_Thistle", "Pickable_Mushroom_Magecap",
        "Rock_3", "RockDolmen_1", "dvergrprops_crate", "YggaShoot2" };

    public static void AddInteriorCopies()
    {
        // The room proxy supplies the floor. Its furnishings must load with it.
        foreach (string source in new[]
        {
            "piece_table_round", "piece_chair", "piece_throne01", "piece_bench01",
            "goblin_bed", "goblin_woodwall_2m", "goblin_woodwall_2m_ribs", "rug_fur", "rug_straw"
        })
        {
            DungeonPackRegistrar.RegisterKitClone(new KitClone
            {
                Name = "MWL_Razk_" + source,
                VanillaSource = source,
                Strip = StripFlags.PieceWNTZNV,
                Configure = copy => Object.DestroyImmediate(copy.GetComponent<DropOnDestroyed>())
            });
        }

        // Use the standing brazier's warmth radius. Its PlayerBase area would block the cave spawners.
        GameObject brazier = PrefabManager.Instance.CreateClonedPrefab("MWL_MountainKit_brazier", "MountainKit_brazier");
        SphereCollider? warmth = brazier?.transform.Find("_enabled_high/FireWarmth")?.GetComponent<SphereCollider>();
        if (warmth != null && warmth.isTrigger && warmth.GetComponent<EffectArea>() != null)
        {
            warmth.radius = 5f;
            PrefabManager.Instance.AddPrefab(new CustomPrefab(brazier, false));
        }
        else
        {
            Debug.LogWarning("LocationCustomPrefabs: Missing heat trigger on MWL_MountainKit_brazier");
        }

        foreach (string vanillaName in InteriorCopies)
        {
            GameObject copy = PrefabManager.Instance.CreateClonedPrefab("MWL_" + vanillaName, vanillaName);
            if (copy == null)
            {
                Debug.LogWarning("LocationCustomPrefabs: Could not create MWL_" + vanillaName);
                continue;
            }

            StaticPhysics physics = copy.GetComponent<StaticPhysics>();
            physics.m_fall = false;
            physics.m_pushUp = false;
            PrefabManager.Instance.AddPrefab(new CustomPrefab(copy, false));
        }
    }

    public static void AddPortRunestonePrefabs()
    {
        AddRunestone("MWL_Port1_Runestone1", "$mwl_port1_runestone", "$mwl_port1_runestone_text");
        AddRunestone("MWL_Port2_Runestone1", "$mwl_port2_runestone", "$mwl_port2_runestone_text");
        AddRunestone("MWL_Port3_Runestone1", "$mwl_port3_runestone", "$mwl_port3_runestone_text");
        AddRunestone("MWL_Port4_Runestone1", "$mwl_port4_runestone", "$mwl_port4_runestone_text");
        AddRunestone("MWL_Port5_Runestone1", "$mwl_port5_runestone", "$mwl_port5_runestone_text");
    }

    private static void AddRunestone(string prefabName, string nameKey, string textKey)
    {
        GameObject runestone = Prefabs.AddRuneStonePrefab(prefabName, "RuneStone_Mistlands_bosshint");
        if (runestone == null) return;

        RuneStone rs = runestone.GetComponent<RuneStone>();
        rs.m_name = nameKey;
        rs.m_text = textKey;
        rs.m_pinName = "";
        rs.m_pinType = Minimap.PinType.None;
        rs.m_locationName = "";
    }
}

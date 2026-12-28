
using System;
using System.Collections.Generic;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using More_World_Locations_AIO.Shipments;
using More_World_Locations_AIO.Utils;
using SoftReferenceableAssets;
using UnityEngine;

namespace Common;

public class LocationManager
{
    public enum LocationPosition
    {
        Interior,
        Exterior
    }
    
    public static LocationManager instance;
    public static LocationManager Instance => instance ??= new LocationManager();
    
    // Original method used by most mods
    // Added check for new loot list version
    // public static void AddLocation(AssetBundle assetBundle, string locationName, string creatureYAMLContent, string creatureListName, int creatureCount, string lootYAMLContent, string lootListName, LocationConfig locationConfig)
    // {
    //     var locationGameObject = assetBundle.LoadAsset<GameObject>(locationName);
    //     GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
    //     
    //     CreatureManager.SetupCreatures(LocationPosition.Exterior,creatureListName,jotunnLocationContainer,creatureCount,creatureYAMLContent);
    //     
    //     if (LootManager.isLootListVersion2(lootYAMLContent))
    //     {
    //         List<DropTable.DropData> dropDataList = LootManager.ParseContainerYaml_v2(lootListName, lootYAMLContent);
    //         List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
    //         LootManager.SetupChestLoot(locationChestContainers,dropDataList);
    //     }
    //     else
    //     {
    //         List<string> lootList = LootManager.CreateLootList(lootListName, lootYAMLContent);
    //         List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
    //         LootManager.SetupChestLoot(locationChestContainers,lootList);   
    //         var locationDropOnDestroyedLoot = LootManager.GetLocationsDropOnDestroyeds(jotunnLocationContainer,LocationPosition.Exterior);
    //         if (locationDropOnDestroyedLoot != null)
    //         {
    //             LootManager.SetupDropOnDestroyedLoot(locationDropOnDestroyedLoot,lootList);
    //         }
    //     }
    //     CustomLocation customLocation = new CustomLocation(jotunnLocationContainer, fixReference: true, locationConfig);
    //     
    //     ZoneManager.Instance.AddCustomLocation(customLocation);
    // }
    
    // Alternate method that doesn't use creatureCount
    // Alternate method to check for new loot list version
    public static void AddLocation(AssetBundle assetBundle, string locationName, string creatureYAMLContent, string creatureListName, string lootYAMLContent, string lootListName, LocationConfig locationConfig)
    {
        GameObject locationGameObject = assetBundle.LoadAsset<GameObject>(locationName);
        GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
        
        CreatureManager.SetupCreatures(creatureListName,jotunnLocationContainer,creatureYAMLContent);

        if (LootManager.isLootListVersion2(lootYAMLContent))
        {
            List<DropTable.DropData> dropDataList = LootManager.ParseContainerYaml_v2(lootListName, lootYAMLContent);
            List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
            LootManager.SetupChestLoot(locationChestContainers,dropDataList);
        }
        else
        {
            List<string> lootList = LootManager.CreateLootList(lootListName, lootYAMLContent);
            List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
            LootManager.SetupChestLoot(locationChestContainers,lootList);   
        }
        CustomLocation customLocation = new CustomLocation(jotunnLocationContainer, fixReference: true, locationConfig);
        
        ZoneManager.Instance.AddCustomLocation(customLocation);
    }
    
    // No creature count
    // Includes new lootList versions
    // Accept just locationConfiguration
    public static void AddLocation(AssetBundle assetBundle, string locationName, LocationConfiguration locationConfiguration, LocationConfig locationConfig, YAMLManager yamlManager)
    {
        var locationGameObject = assetBundle.LoadAsset<GameObject>(locationName);
        GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
        
        CreatureManager.SetupCreatures(locationConfiguration.CreatureList.Value,jotunnLocationContainer,yamlManager.GetCreatureYamlContent(locationConfiguration.CreatureYaml.Value));

        if (LootManager.isLootListVersion2(yamlManager.GetLootYamlContent(locationConfiguration.LootYaml.Value)))
        {
            List<DropTable.DropData> dropDataList = LootManager.ParseContainerYaml_v2(locationConfiguration.LootList.Value, yamlManager.GetLootYamlContent(locationConfiguration.LootYaml.Value));
            List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
            LootManager.SetupChestLoot(locationChestContainers,dropDataList);
        }
        else
        {
            List<string> lootList = LootManager.CreateLootList(locationConfiguration.LootList.Value, yamlManager.GetLootYamlContent(locationConfiguration.LootYaml.Value));
            List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
            LootManager.SetupChestLoot(locationChestContainers,lootList);   
        }
        
        CustomLocation customLocation = new CustomLocation(jotunnLocationContainer, fixReference: true, locationConfig);
        
        ZoneManager.Instance.AddCustomLocation(customLocation);
    }
    
    // Simplified method to just accept location without loot or creature modifications
    public static void AddLocation(AssetBundle assetBundle, string locationName, LocationConfig locationConfig)
    {
        var locationGameObject = assetBundle.LoadAsset<GameObject>(locationName);
        GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
        CustomLocation customLocation = new CustomLocation(jotunnLocationContainer, fixReference: true, locationConfig);
        ZoneManager.Instance.AddCustomLocation(customLocation);
    }
    
    // Simplified method to just accept location: Loot: Yes, Creature: No
    public static void AddLocation(AssetBundle assetBundle, string locationName, string lootYAMLContent, string lootListName, LocationConfig locationConfig)
    {
        var locationGameObject = assetBundle.LoadAsset<GameObject>(locationName);
        GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
        
        if (LootManager.isLootListVersion2(lootYAMLContent))
        {
            List<DropTable.DropData> dropDataList = LootManager.ParseContainerYaml_v2(lootListName, lootYAMLContent);
            List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
            LootManager.SetupChestLoot(locationChestContainers,dropDataList);
        }
        else
        {
            List<string> lootList = LootManager.CreateLootList(lootListName, lootYAMLContent);
            List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
            LootManager.SetupChestLoot(locationChestContainers,lootList);   
        }
        
        CustomLocation customLocation = new CustomLocation(jotunnLocationContainer, fixReference: true, locationConfig);
        
        ZoneManager.Instance.AddCustomLocation(customLocation);
    }
    
    // Modified to accept a location gameObject instead of asset bundle
    public static void AddLocation(GameObject locationGameObject, LocationConfig locationConfig)
    {
        GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
        
        CustomLocation customLocation = new CustomLocation(jotunnLocationContainer, fixReference: true, locationConfig);
        
        ZoneManager.Instance.AddCustomLocation(customLocation);
    }
    
    public static void AddEventLocation(AssetBundle assetBundle, string locationName, string creatureYAMLContent, string creatureListName, string lootYAMLContent, string lootListName, LocationConfig locationConfig)
    {
        var locationGameObject = assetBundle.LoadAsset<GameObject>(locationName);
        GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
        
        CreatureManager.SetupCreatures(creatureListName,jotunnLocationContainer,creatureYAMLContent);

        if (LootManager.isLootListVersion2(lootYAMLContent))
        {
            List<DropTable.DropData> dropDataList = LootManager.ParseContainerYaml_v2(lootListName, lootYAMLContent);
            List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
            LootManager.SetupChestLoot(locationChestContainers,dropDataList);
        }
        else
        {
            List<string> lootList = LootManager.CreateLootList(lootListName, lootYAMLContent);
            List<Container> locationChestContainers = LootManager.GetLocationsContainers(jotunnLocationContainer);
            LootManager.SetupChestLoot(locationChestContainers,lootList);
        }
        
        GameObject eventStone = jotunnLocationContainer.FindDeepChild("MWL_EventStone").gameObject;
        if (!eventStone)
        {
            WarpLogger.Logger.LogDebug("Failed to find EventStone");
        }
        
        eventStone.GetComponent<EffectArea>().m_statusEffect = "GoblinShaman_shield";
        
        CustomLocation customLocation = new CustomLocation(jotunnLocationContainer, fixReference: true, locationConfig);
        
        ZoneManager.Instance.AddCustomLocation(customLocation);
    }

    
    
    
    // New Soft Reference method
    public static void AddLocation(string locationName, LocationConfiguration locationConfiguration, LocationConfig locationConfig, YAMLManager yamlManager)
    {
        SoftReference<GameObject> softReferencePrefab = Jotunn.Managers.AssetManager.Instance.GetSoftReference<GameObject>(locationName);
        
        Jotunn.Managers.AssetManager.Instance.ResolveMocksOnLoad(
            softReferencePrefab.m_assetID,
            null,
            resolvedObj =>
            {
                CreatureDB.SetupCreatures(
                    LocationCreatureMapping.GetCreatureListForLocation(locationName),
                    resolvedObj as GameObject);
            });
        
        Jotunn.Managers.AssetManager.Instance.ResolveMocksOnLoad(
            softReferencePrefab.m_assetID,
            null,
            resolvedObj => 
            {
                LootDB.SetupLoot(
                    locationConfig.Biome,
                    resolvedObj as GameObject);
            });
    
        CustomLocation customLocation = new 
            CustomLocation(
                softReferencePrefab,
                true,
                locationConfig);
        
        ZoneManager.Instance.AddCustomLocation(customLocation);
    }
    
    public static void AddLocation(string locationName, LocationConfig locationConfig)
    {
        SoftReference<GameObject> softReferencePrefab = Jotunn.Managers.AssetManager.Instance.GetSoftReference<GameObject>(locationName);

        Action<GameObject>? onLoad = locationConfig.Group == "MWL_Ports" ? PortPrefabs.AddBountyAnchor : null;
        if (locationName is "MWL_HighWatch1" or "MWL_RustPit1")
            onLoad = prefab => UseFixedCrates(prefab, locationName == "MWL_HighWatch1");
        AssetManager.Instance.ResolveMocksOnLoad<GameObject>(softReferencePrefab, null, onLoad);

        CustomLocation customLocation = new
            CustomLocation(
                softReferencePrefab,
                true,
                locationConfig);

        ZoneManager.Instance.AddCustomLocation(customLocation);
    }

    // Keep the revised Mistlands layouts. Only the High Watch ground crate follows terrain.
    private static void UseFixedCrates(GameObject prefab, bool highWatch)
    {
        GameObject fixedCrate = PrefabManager.Instance.GetPrefab("MWL_dvergrprops_crate");
        if (!fixedCrate) return;
        Transform[] children = prefab.GetComponentsInChildren<Transform>(true);
        for (int i = children.Length - 1; i >= 0; --i)
        {
            Transform crate = children[i];
            if (crate.name != "dvergrprops_crate" && crate.name != "dvergrprops_crate(Clone)") continue;
            if (crate.parent.name != "Blueprint" || (highWatch && crate.localPosition.y < 1f)) continue;
            GameObject copy = UnityEngine.Object.Instantiate(fixedCrate, crate.parent, false);
            copy.name = fixedCrate.name;
            copy.transform.SetLocalPositionAndRotation(crate.localPosition, crate.localRotation);
            copy.transform.localScale = crate.localScale;
            copy.transform.SetSiblingIndex(crate.GetSiblingIndex());
            copy.SetActive(crate.gameObject.activeSelf);
            UnityEngine.Object.DestroyImmediate(crate.gameObject);
        }
    }

    // Soft Reference method for locations with an interior.
    // Optionally registers a Jotunn DungeonGeneratorTheme so the DungeonGenerator can match
    // custom rooms by theme name. Sets Location.m_interiorPrefab when the prefab resolves,
    // because the bundled reference points at a mock in another bundle and loads as null,
    // and Location.Awake instantiates it.
    public static void AddLocation(string locationName, LocationConfig locationConfig, string dungeonTheme, string interiorPrefabName)
    {
        SoftReference<GameObject> softReferencePrefab = Jotunn.Managers.AssetManager.Instance.GetSoftReference<GameObject>(locationName);

        Jotunn.Managers.AssetManager.Instance.ResolveMocksOnLoad(
            softReferencePrefab.m_assetID,
            null,
            resolvedObj =>
            {
                GameObject prefab = resolvedObj as GameObject;
                if (prefab == null)
                {
                    WarpLogger.Logger.LogError($"Location {locationName} resolved to null GameObject");
                    return;
                }

                if (locationName == "MWL_FlintHollow1")
                {
                    prefab.transform.Find("Exterior/Gateway").GetComponent<Teleport>().m_enterText = "Flint Hollow";
                }
                else if (locationName == "MWL_TinGrotto1")
                {
                    // ZoneSystem rolls each RandomSpawn with the location seed before creating network objects.
                    int guaranteed = 2;
                    foreach (Transform child in prefab.transform.Find("Interior"))
                    {
                        if (child.name != "MWL_MineRock_Tin" && child.name != "MWL_MineRock_Tin(Clone)") continue;
                        if (guaranteed > 0)
                        {
                            --guaranteed;
                            continue;
                        }
                        if (!child.TryGetComponent(out RandomSpawn chance))
                            chance = child.gameObject.AddComponent<RandomSpawn>();
                        chance.m_chanceToSpawn = 50f;
                    }
                }

                if (!string.IsNullOrEmpty(dungeonTheme))
                {
                    DungeonManager.Instance.RegisterDungeonTheme(prefab, dungeonTheme);
                }

                if (!string.IsNullOrEmpty(interiorPrefabName))
                {
                    Location locationComponent = prefab.GetComponent<Location>();
                    if (locationComponent == null)
                    {
                        WarpLogger.Logger.LogError($"Location {locationName} has no Location component; cannot set interior prefab");
                    }
                    else
                    {
                        GameObject interiorPrefab = Jotunn.Managers.PrefabManager.Cache.GetPrefab<GameObject>(interiorPrefabName);
                        if (interiorPrefab == null)
                        {
                            WarpLogger.Logger.LogError($"Could not find interior prefab '{interiorPrefabName}' for {locationName}");
                        }
                        else
                        {
                            locationComponent.m_interiorPrefab = interiorPrefab;
                        }
                    }
                }
            });

        CustomLocation customLocation = new
            CustomLocation(
                softReferencePrefab,
                true,
                locationConfig);

        ZoneManager.Instance.AddCustomLocation(customLocation);
    }

    
    
}

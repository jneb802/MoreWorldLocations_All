
using System;
using System.Collections.Generic;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using More_World_Locations_AIO;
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
    
    private static void RegisterEmbedded(GameObject root, LocationConfig config)
    {
        // ZoneManager fixes embedded references before raising this event.
        void AfterRegistration()
        {
            ZoneManager.OnLocationsRegistered -= AfterRegistration;
            SizedPieces.Apply(root);
        }

        ZoneManager.OnLocationsRegistered += AfterRegistration;
        ZoneManager.Instance.AddCustomLocation(new CustomLocation(root, true, config));
    }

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
        RegisterEmbedded(jotunnLocationContainer, locationConfig);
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
        
        RegisterEmbedded(jotunnLocationContainer, locationConfig);
    }
    
    // Simplified method to just accept location without loot or creature modifications
    public static void AddLocation(AssetBundle assetBundle, string locationName, LocationConfig locationConfig)
    {
        var locationGameObject = assetBundle.LoadAsset<GameObject>(locationName);
        GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
        RegisterEmbedded(jotunnLocationContainer, locationConfig);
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
        
        RegisterEmbedded(jotunnLocationContainer, locationConfig);
    }
    
    // Modified to accept a location gameObject instead of asset bundle
    public static void AddLocation(GameObject locationGameObject, LocationConfig locationConfig)
    {
        GameObject jotunnLocationContainer = ZoneManager.Instance.CreateLocationContainer(locationGameObject);
        
        RegisterEmbedded(jotunnLocationContainer, locationConfig);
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
        
        RegisterEmbedded(jotunnLocationContainer, locationConfig);
    }

    
    
    
    public static void AddLocation(string locationName, LocationConfiguration locationConfiguration, LocationConfig locationConfig, YAMLManager yamlManager)
    {
        SoftReference<GameObject> prefab = AssetManager.Instance.GetSoftReference<GameObject>(locationName);
        AssetManager.Instance.ResolveMocksOnLoad<GameObject>(prefab, null, root =>
        {
            CreatureDB.SetupCreatures(LocationCreatureMapping.GetCreatureListForLocation(locationName), root);
            LootDB.SetupLoot(locationConfig.Biome, root);
        });
        RegisterSoft(prefab, locationConfig);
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
                if (resolvedObj is not GameObject prefab)
                {
                    WarpLogger.Logger.LogError($"Location {locationName} resolved to null GameObject");
                    return;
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

        RegisterSoft(softReferencePrefab, locationConfig);
    }

    private static void RegisterSoft(SoftReference<GameObject> prefab, LocationConfig config)
    {
        // CustomLocation registers OnLocationResolve first. It activates the root
        // and prepares RandomSpawn before we rename the same child objects.
        CustomLocation location = new CustomLocation(prefab, true, config);
        AssetManager.Instance.ResolveMocksOnLoad<GameObject>(prefab, null, SizedPieces.Apply);
        ZoneManager.Instance.AddCustomLocation(location);
    }

    
    
}

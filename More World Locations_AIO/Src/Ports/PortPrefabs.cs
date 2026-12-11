using Jotunn.Entities;
using More_World_Locations_AIO.Managers;
using UnityEngine;
using JotunnPrefabManager = Jotunn.Managers.PrefabManager;

namespace More_World_Locations_AIO.Shipments;

public static class PortPrefabs
{
    // Port chests are exact copies of the vanilla chests. Existing worlds may hold them, so the names stay.
    private static readonly (string Name, string VanillaSource)[] PortContainers =
    {
        ("MWL_portContainer_woodChest", "piece_chest_wood"),
        ("MWL_portContainer_finewoodChest", "piece_chest"),
        ("MWL_portContainer_blackmetalChest", "piece_chest_blackmetal"),
    };

    public static void AddPortPrefabs()
    {
        AddPortTrader();

        foreach ((string name, string vanillaSource) in PortContainers)
        {
            GameObject container = JotunnPrefabManager.Instance.CreateClonedPrefab(name, vanillaSource);
            if (container == null)
            {
                Debug.LogError($"PortPrefabs: could not clone '{vanillaSource}' for '{name}'");
                continue;
            }
            JotunnPrefabManager.Instance.AddPrefab(new CustomPrefab(container, fixReference: false));
        }
    }

    // Ports 1-9 reference JVLmock_PortTrader, which Jotunn resolves to this prefab.
    private static void AddPortTrader()
    {
        GameObject portTrader = JotunnPrefabManager.Instance.CreateClonedPrefab("PortTrader", "Haldor");
        if (portTrader == null)
        {
            Debug.LogError("PortPrefabs: could not clone 'Haldor' for 'PortTrader'");
            return;
        }

        PortTrader trader = portTrader.AddComponent<PortTrader>();
        if (portTrader.TryGetComponent(out Trader vanillaTrader))
        {
            trader.m_standRange = vanillaTrader.m_standRange;
            trader.m_greetRange = vanillaTrader.m_greetRange;
            trader.m_byeRange = vanillaTrader.m_byeRange;
            trader.m_hideDialogDelay = vanillaTrader.m_hideDialogDelay;
            trader.m_randomTalkInterval = vanillaTrader.m_randomTalkInterval;
            trader.m_dialogHeight = vanillaTrader.m_dialogHeight;
            trader.m_randomTalkFX = vanillaTrader.m_randomTalkFX;
            trader.m_randomGreetFX = vanillaTrader.m_randomGreetFX;
            trader.m_randomGoodbyeFX = vanillaTrader.m_randomGoodbyeFX;
        }
        portTrader.RemoveAllComponents<MonoBehaviour>(false, typeof(ZNetView), typeof(PortTrader));
        portTrader.AddComponent<Port>();

        JotunnPrefabManager.Instance.AddPrefab(new CustomPrefab(portTrader, fixReference: false));
        ShipmentManager.PrefabsToSearch.Add("PortTrader");
    }
}

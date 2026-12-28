using Jotunn.Entities;
using Jotunn.Managers;
using More_World_Locations_AIO.Managers;
using UnityEngine;
using JotunnPrefabManager = Jotunn.Managers.PrefabManager;
using Object = UnityEngine.Object;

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

    // PraetorisClient registers the network prefab. Other games keep an empty marker.
    internal static void AddBountyAnchor(GameObject port)
    {
        Transform marker = port.transform.Find("MWL_BountyAnchor");
        if (!marker) return;

        GameObject anchor = JotunnPrefabManager.Instance.GetPrefab("PraetorisBountyNPC");
        if (!anchor) return;

        GameObject instance = Object.Instantiate(anchor, marker, false);
        instance.name = anchor.name;
        instance.SetActive(true);
    }

    // Ports 1-8 reference JVLmock_PortTrader, which Jotunn resolves to this prefab.
    private static void AddPortTrader()
    {
        GameObject haldor = JotunnPrefabManager.Instance.GetPrefab("Haldor");
        if (haldor == null)
        {
            Debug.LogError("PortPrefabs: could not find 'Haldor' for 'PortTrader'");
            return;
        }

        // CreateClonedPrefab refuses the name: the PortInit trader blueprint has a child named PortTrader.
        GameObject inactiveParent = new GameObject("MWL_PortTraderClone");
        inactiveParent.SetActive(false);
        Object.DontDestroyOnLoad(inactiveParent);
        GameObject portTrader = AssetManager.Instance.ClonePrefab(haldor, "PortTrader", inactiveParent.transform);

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
        Object.Destroy(inactiveParent);
        ShipmentManager.PrefabsToSearch.Add("PortTrader");
    }
}

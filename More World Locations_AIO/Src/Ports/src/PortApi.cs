using System;
using System.Collections.Generic;
using UnityEngine;

namespace More_World_Locations_AIO;

/// <summary>
/// The supported way for other mods to use MWL's shipping ports: find the ports and their locations, check what a player
/// may travel with, and hand travel to and from the ports to the port map. MWL depends on no caller. A caller binds to
/// these static members (directly, or by reflection with <see cref="ApiVersion"/>) and decides itself who may travel.
/// </summary>
public static class PortApi
{
    /// <summary>Changes when a member's meaning or signature changes.</summary>
    public const int ApiVersion = 1;

    private static readonly string[] LegacyPortPrefabNames =
    {
        "MWL_PortLocation",
        "MWL_DragonPort1",
        "MWL_PortStone1",
    };

    private static readonly HashSet<string> KnownPortPrefabNames = BuildKnownPortPrefabNames();

    private static HashSet<string> BuildKnownPortPrefabNames()
    {
        HashSet<string> names = new(StringComparer.Ordinal);
        foreach (MWLLocation port in LocationDefinitions.Ports)
        {
            if (!string.IsNullOrWhiteSpace(port.Name))
                names.Add(port.Name.Trim());
        }
        foreach (string legacy in LegacyPortPrefabNames)
            names.Add(legacy);
        return names;
    }

    internal static bool IsPortLocation(ZoneSystem.ZoneLocation? location) =>
        location != null && (location.m_group == "MWL_Ports" || KnownPortPrefabNames.Contains(location.m_prefabName ?? ""));

    /// <summary>
    /// Generation-time port location classifier: true when <paramref name="prefabName"/> is an MWL shipping port
    /// location prefab (built-in <see cref="LocationDefinitions.Ports"/>, legacy port prefabs, or a registered
    /// <c>ZoneSystem.ZoneLocation</c> in group <c>MWL_Ports</c>). Safe to call before zones or port traders spawn.
    /// </summary>
    public static bool IsPortLocation(string prefabName)
    {
        if (string.IsNullOrWhiteSpace(prefabName)) return false;
        string trimmed = prefabName.Trim();
        if (KnownPortPrefabNames.Contains(trimmed)) return true;
        ZoneSystem? zs = ZoneSystem.instance;
        if (!ReferenceEquals(zs, null) && zs != null)
        {
            ZoneSystem.ZoneLocation? definition = zs.GetLocation(trimmed);
            if (definition != null && IsPortLocation(definition)) return true;
        }
        return false;
    }

    /// <summary>
    /// Returns the distinct MWL shipping port location prefab names in deterministic sorted order.
    /// Safe to call at startup or generation time before port trader ZDOs exist.
    /// </summary>
    public static string[] GetPortPrefabNames()
    {
        HashSet<string> names = new(KnownPortPrefabNames, StringComparer.Ordinal);
        ZoneSystem? zs = ZoneSystem.instance;
        if (!ReferenceEquals(zs, null) && zs != null && zs.m_locations != null)
        {
            foreach (ZoneSystem.ZoneLocation location in zs.m_locations)
            {
                if (IsPortLocation(location) && !string.IsNullOrWhiteSpace(location.m_prefabName))
                    names.Add(location.m_prefabName.Trim());
            }
        }
        string[] result = new string[names.Count];
        names.CopyTo(result);
        Array.Sort(result, StringComparer.Ordinal);
        return result;
    }

    private static bool IsPortTrader(ZDO port)
    {
        int prefab = port.GetPrefab();
        return prefab == "MWL_PortTrader".GetStableHashCode() || prefab == "PortTrader".GetStableHashCode();
    }

    /// <summary>
    /// Every port trader ZDO this machine knows. The server scans the world every 10 s and sends the ports to every
    /// client, so a client knows the ports it has never visited.
    /// </summary>
    public static List<ZDO> GetPorts() =>
        ZNet.instance != null && ZNet.instance.IsServer() ? ShipmentManager.GetServerPorts() : new List<ZDO>(ShipmentManager.GetPorts());

    /// <summary>The port's stable id (PortGUID) and its name. False for a ZDO that is not a named port.</summary>
    public static bool TryGetPort(ZDO port, out string guid, out string name)
    {
        guid = port?.GetString("PortGUID") ?? ""; name = port?.GetString("PortName") ?? "";
        return port != null && IsPortTrader(port) && guid.Length > 0 && name.Length > 0;
    }

    /// <summary>Resolves a port trader to the centre of its port location, for example to find the road that ends there.</summary>
    public static bool TryGetLocation(ZDO port, out Vector3 center)
    {
        center = default;
        if (port == null || ZoneSystem.instance == null || string.IsNullOrEmpty(port.GetString("PortGUID")) || !IsPortTrader(port)) return false;
        float best = float.MaxValue;
        if (ZNet.instance != null && !ZNet.instance.IsServer())
        {
            // Clients receive the port locations through MWL's own synchronization.
            foreach (PortManager.PortLocation location in PortManager.GetPortLocations())
            {
                Vector3 position = new(location.Position.x, location.Position.y, location.Position.z);
                ZoneSystem.ZoneLocation definition = ZoneSystem.instance.GetLocation(location.PrefabName);
                if (definition == null || !IsPortLocation(definition)) continue;
                float distance = global::Utils.DistanceXZ(position, port.GetPosition());
                if (distance > Mathf.Max(10f, definition.m_exteriorRadius) || distance >= best) continue;
                best = distance; center = position;
            }
            return best < float.MaxValue;
        }
        foreach (ZoneSystem.LocationInstance location in ZoneSystem.instance.GetLocationList())
        {
            if (!IsPortLocation(location.m_location)) continue;
            float distance = global::Utils.DistanceXZ(location.m_position, port.GetPosition());
            if (distance > Mathf.Max(10f, location.m_location.m_exteriorRadius) || distance >= best) continue;
            best = distance; center = location.m_position;
        }
        return best < float.MaxValue;
    }

    /// <summary>True when the player has discovered the port (talked to its trader).</summary>
    public static bool IsKnownPort(Player player, string guid) =>
        player != null && !string.IsNullOrEmpty(guid) && player.IsKnownPort(new ShipmentManager.PortID(guid, ""));

    /// <summary>The native teleport item rule that port travel uses.</summary>
    public static bool CanTravel(Player player) => player != null && player.IsTeleportable(allowAllItems: false);

    /// <summary>
    /// Opens the port map from any place (for example a road wagon at <paramref name="origin"/>). It offers the ports in
    /// <paramref name="portFares"/> (PortGUID to coins) that the player has discovered, each at its given fare. The
    /// confirmation and the native teleport item rule are the port teleport's own. When the player confirms,
    /// <paramref name="approve"/> receives the PortGUID and an action that takes the fare and teleports; the caller runs it
    /// once it approves the trip (for example after its server has checked it), or not at all. False when the map cannot
    /// open (a world played without a map).
    /// </summary>
    public static bool OpenTravelMap(Vector3 origin, string originName, IDictionary<string, int> portFares, Action<string, Action> approve)
    {
        if (!PortMap.Available || portFares == null || approve == null) return false;
        PortMap.OpenForTravel(origin, originName ?? "", portFares, approve);
        return true;
    }

    private static readonly List<Action<ZDO, Vector3>> Sources = new();
    internal static bool HasPortMapSources => Sources.Count > 0;

    /// <summary>
    /// Asks to be told each time the port map opens from a port (the port panel's Teleport tab), with the port's ZDO and
    /// position. The caller answers with <see cref="AddPortMapDestinations"/>, now or later, while that map is open.
    /// </summary>
    public static void AddPortMapSource(Action<ZDO, Vector3> opened)
    {
        if (opened != null && !Sources.Contains(opened)) Sources.Add(opened);
    }

    internal static void PortMapOpened(ZDO port, Vector3 position)
    {
        foreach (Action<ZDO, Vector3> source in Sources.ToArray())
        {
            try { source(port, position); }
            catch (Exception e) { More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogWarning("A port map source failed: " + e); }
        }
    }

    /// <summary>
    /// Adds travel destinations that are not ports (for example road wagons) to the port map while it is open from
    /// <paramref name="fromPort"/>. The four lists are parallel: an id, the name shown, the arrival position and the fare
    /// in coins. When the player confirms one, <paramref name="approve"/> receives its id and an action that takes the
    /// fare and teleports to its position. False when the map is not open from that port.
    /// </summary>
    public static bool AddPortMapDestinations(ZDO fromPort, IList<string> ids, IList<string> names, IList<Vector3> positions,
        IList<int> fares, Action<string, Action> approve)
    {
        if (fromPort == null || ids == null || names == null || positions == null || fares == null || approve == null) return false;
        if (names.Count != ids.Count || positions.Count != ids.Count || fares.Count != ids.Count) return false;
        List<Port.PortInfo> destinations = new();
        for (int i = 0; i < ids.Count; i++)
            if (!string.IsNullOrEmpty(ids[i])) destinations.Add(new Port.PortInfo(ids[i], names[i] ?? "", positions[i], fares[i]));
        return PortMap.AddDestinations(fromPort, destinations, approve);
    }
}

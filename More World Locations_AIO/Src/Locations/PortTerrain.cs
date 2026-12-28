using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class PortTerrain
{
    private const string Port = "MWL_Port8";
    private static readonly int PortHash = Port.GetStableHashCode();
    private static readonly int Channel = "MWL_Port8_Channel".GetStableHashCode();

    // SetLocation runs only when the game creates a proxy. It can spawn it immediately.
    [HarmonyPrefix, HarmonyPatch(typeof(LocationProxy), nameof(LocationProxy.SetLocation))]
    private static void MarkNewPort(string location, ZNetView ___m_nview)
    {
        if (location == Port)
            ___m_nview.GetZDO().Set(Channel, 1);
    }

    // The save keeps the pieces, but the proxy recreates the terrain on every load.
    // Both modifiers start inactive so only one registers with the heightmap.
    [HarmonyPostfix, HarmonyPatch(typeof(LocationProxy), "SpawnLocation")]
    private static void LoadTerrain(bool __result, ZNetView ___m_nview, GameObject ___m_instance)
    {
        if (!__result) return;
        ZDO data = ___m_nview.GetZDO();
        if (data.GetInt(ZDOVars.s_location) != PortHash) return;

        string layout = data.GetInt(Channel) == 0 ? "MWL_Port8_Terrain540" : "MWL_Port8_Terrain1";
        ___m_instance.transform.Find(layout).gameObject.SetActive(true);
    }
}

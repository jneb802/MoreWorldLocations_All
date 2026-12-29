using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal sealed class BridgeBuilder : MonoBehaviour, Interactable, Hoverable
{
    // #303 supplies the character model and a single child at the builder's feet.
    [HarmonyPostfix, HarmonyPatch(typeof(Location), nameof(Location.Awake))]
    private static void Attach(Location __instance)
    {
        Transform spot = __instance.transform.Find("MWL_BridgeBuilder");
        if (spot && !spot.GetComponent<BridgeBuilder>()) Bind(spot.gameObject);
    }

    private static void Bind(GameObject spot)
    {
        spot.layer = LayerMask.NameToLayer("piece");
        if (!spot.GetComponent<Collider>())
        {
            CapsuleCollider body = spot.AddComponent<CapsuleCollider>();
            body.center = Vector3.up * .9f;
            body.height = 1.8f;
            body.radius = .45f;
        }
        spot.AddComponent<BridgeBuilder>();
    }

    public string GetHoverName() => "Nyrad";
    public float GetHoverOffset() => 0;
    public string GetHoverText() => Localization.instance.Localize("Nyrad\n[<color=yellow><b>$KEY_Use</b></color>] Bridge jobs");
    public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (!hold && user == Player.m_localPlayer) BridgeMap.Browse(transform.position);
        return false;
    }

#if DEBUG
    private static GameObject? preview;

    [HarmonyPostfix, HarmonyPatch(typeof(Terminal), nameof(Terminal.InitTerminal))]
    private static void Commands()
    {
        new Terminal.ConsoleCommand("mwl_builder", "Place Nyrad. Add practice for local test jobs.", args =>
        {
            Player player = Player.m_localPlayer;
            if (!player) return;
            if (args.Length == 2 && args[1] == "practice")
            {
                if (!ZNet.instance.IsServer() || ZNet.instance.GetPeers().Count > 0) return;
                BridgeServer.Practice(player.transform.position);
            }
            GameObject prefab = Prefabs.vendorNpcBundle.LoadAsset<GameObject>("MWL_BlackForestBlacksmith1_Vendor");
            if (!prefab) return;
            Destroy(preview);
            preview = new GameObject("Nyrad");
            preview.SetActive(false);
            Vector3 position = player.transform.position + player.transform.forward * 2;
            if (ZoneSystem.instance.GetGroundHeight(position, out float ground)) position.y = ground;
            preview.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-player.transform.forward));
            GameObject model = Instantiate(prefab, preview.transform, false);
            foreach (MonoBehaviour script in model.GetComponentsInChildren<MonoBehaviour>(true))
                if (script) DestroyImmediate(script);
            foreach (Collider hit in model.GetComponentsInChildren<Collider>(true)) hit.enabled = false;
            model.SetActive(true);
            Bind(preview);
            preview.SetActive(true);
        }, isCheat: true);
    }
#endif
}

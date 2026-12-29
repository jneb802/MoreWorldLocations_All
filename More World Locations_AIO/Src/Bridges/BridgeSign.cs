using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

// Local scenery only. The server tests the player's distance and the actual crossing.
[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
internal sealed class BridgeSign : MonoBehaviour
{
    private GameObject? board;
    private GameObject? marks;
    private string id = "";
    private string failure = "";
    private Material? timber, red;

    private static void Postfix()
    {
        if (!ZNet.instance.IsDedicated()) ZNetScene.instance.gameObject.AddComponent<BridgeSign>();
    }

    private void Start()
    {
        BridgeServer.Received += Result;
        InvokeRepeating(nameof(CheckBank), .5f, .5f);
    }

    private void OnDestroy()
    {
        BridgeServer.Received -= Result;
        Destroy(board);
        Destroy(marks);
        Destroy(timber);
        Destroy(red);
    }

    private void CheckBank()
    {
        BridgeJob? job = BridgeMap.Active;
        Player player = Player.m_localPlayer;
        if (job == null || !player || global::Utils.DistanceXZ(player.transform.position, job.Sign) > 60 || id != job.Id)
        {
            Destroy(board);
            Destroy(marks);
            failure = id == job?.Id ? failure : "";
            id = job?.Id ?? "";
            return;
        }
        if (board || !ZoneSystem.instance.GetGroundHeight(job.Sign, out float height)) return;
        board = new GameObject("Bridge test");
        board.transform.position = new Vector3(job.Sign.x, height, job.Sign.z);
        board.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(job.To - job.From, Vector3.up));
        board.layer = LayerMask.NameToLayer("piece");
        BoxCollider hit = board.AddComponent<BoxCollider>();
        hit.center = Vector3.up * 1.1f;
        hit.size = new Vector3(1.3f, 1.2f, .2f);
        board.AddComponent<BankPrompt>().Owner = this;
        Block(board, Vector3.up * .75f, new Vector3(.14f, 1.6f, .14f), false);
        Block(board, Vector3.up * 1.35f, new Vector3(1.3f, .6f, .16f), false);
        foreach (float z in new[] { -.09f, .09f })
        {
            Block(board, new Vector3(0, 1.4f, z), new Vector3(.92f, .07f, .02f), true);
            foreach (float x in new[] { -.36f, .36f })
                Block(board, new Vector3(x, 1.32f, z), new Vector3(.08f, .26f, .02f), true);
        }
    }

    private void Block(GameObject parent, Vector3 position, Vector3 size, bool highlight)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.GetComponent<Collider>().enabled = false;
        block.transform.SetParent(parent.transform, false);
        block.transform.localPosition = position;
        block.transform.localScale = size;
        Renderer renderer = block.GetComponent<Renderer>();
        timber ??= new Material(Shader.Find("Sprites/Default")) { color = new Color(.36f, .18f, .08f) };
        red ??= new Material(Shader.Find("Sprites/Default")) { color = Color.red };
        renderer.sharedMaterial = highlight ? red : timber;
    }

    private void Result(string action, List<BridgeJob> jobs, BridgeTest test)
    {
        if (action != "test") return;
        Destroy(marks);
        failure = test.Passed ? "" : test.Message;
        if (test.Missing.Length == 0) return;
        marks = new GameObject("Missing bridge points");
        foreach (Vector3 point in test.Missing)
        {
            Vector3 bottom = point;
            if (ZoneSystem.instance.GetGroundHeight(point, out float terrain))
                bottom.y = Mathf.Max(terrain, bottom.y);
            Block(marks, bottom + Vector3.up * .55f, new Vector3(.16f, 1.1f, .16f), true);
        }
    }

    private sealed class BankPrompt : MonoBehaviour, Hoverable, Interactable
    {
        internal BridgeSign Owner = null!;
        public string GetHoverName() => "Bridge test";
        public float GetHoverOffset() => 0;
        public string GetHoverText() => Localization.instance.Localize(
            (Owner.failure.Length > 0 ? $"<color=red>{Owner.failure}</color>\n" : "") +
            "[<color=yellow><b>$KEY_Use</b></color>] " + (Owner.failure.Length > 0 ? "Test again" : "Test bridge"));
        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (!hold && user == Player.m_localPlayer) BridgeServer.Send("test", Owner.id);
            return false;
        }
        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    }
}

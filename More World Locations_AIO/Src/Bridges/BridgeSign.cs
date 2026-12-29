using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace More_World_Locations_AIO;

// Local scenery only. The server tests the player's distance and the actual crossing.
[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
internal sealed class BridgeSign : MonoBehaviour
{
    private GameObject? board;
    private GameObject? marks;
    private string id = "";
    private bool failed;
    private Material? red;
    private readonly List<TextMeshPro> labels = new();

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
        BridgePanel.Close();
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
            if (id != job?.Id) failed = false;
            id = job?.Id ?? "";
            return;
        }
        if (board || !ZoneSystem.instance.GetGroundHeight(job.Sign, out float height)) return;
        board = new GameObject("Bridge test");
        board.transform.position = new Vector3(job.Sign.x, height, job.Sign.z);
        board.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(job.To - job.From, Vector3.up));
        board.layer = LayerMask.NameToLayer("piece");
        board.SetActive(false);
        // Clone only local scenery. Strip network, wear and interaction scripts before Awake.
        GameObject sign = Instantiate(ZNetScene.instance.GetPrefab("sign"), board.transform, false);
        TMP_Text face = sign.GetComponent<Sign>().m_textWidget;
        foreach (MonoBehaviour component in sign.GetComponentsInChildren<MonoBehaviour>(true))
            if (component && component != face && !(component is UnityEngine.UI.Graphic)) DestroyImmediate(component);
        foreach (Collider collider in sign.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        sign.transform.localPosition = Vector3.up * 1.55f;
        sign.transform.localScale = Vector3.one * 1.65f;
        face.enableAutoSizing = true;
        face.text = "TEST BRIDGE";
        sign.SetActive(true);
        // Raise the stock sign on a four metre timber post.
        GameObject post = Instantiate(ZNetScene.instance.GetPrefab("wood_pole2"), board.transform, false);
        foreach (MonoBehaviour script in post.GetComponentsInChildren<MonoBehaviour>(true))
            if (script) DestroyImmediate(script);
        foreach (Collider collider in post.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        post.transform.localScale = new Vector3(1, 2, 1);
        post.transform.localPosition = Vector3.down * .2f + Vector3.forward * .2f;
        post.SetActive(true);
        BoxCollider hit = board.AddComponent<BoxCollider>();
        hit.center = Vector3.up * 1.6f;
        hit.size = new Vector3(2, 3.2f, .32f);
        board.AddComponent<BankPrompt>().Owner = this;
        Caption(board, board.transform.position + Vector3.up * 4.5f, "TEST BRIDGE", new Color(1, .78f, .2f));
        board.SetActive(true);
    }

    private void Caption(GameObject parent, Vector3 point, string text, Color color)
    {
        TextMeshPro label = new GameObject("Bridge label").AddComponent<TextMeshPro>();
        label.transform.SetParent(parent.transform, false);
        label.transform.position = point;
        label.font = ZNetScene.instance.GetPrefab("sign").GetComponent<Sign>().m_textWidget.font;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 6;
        label.color = color;
        label.outlineWidth = .24f;
        label.text = text;
        labels.Add(label);
    }

    private void LateUpdate()
    {
        if (labels.Count == 0 || !GameCamera.instance) return;
        Transform camera = GameCamera.instance.transform;
        for (int i = labels.Count - 1; i >= 0; i--)
        {
            if (!labels[i]) { labels.RemoveAt(i); continue; }
            Transform label = labels[i].transform;
            label.rotation = camera.rotation;
            label.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(camera.position, label.position) / 15, .5f, 2);
        }
    }

    private void Result(string action, List<BridgeJob> jobs, BridgeTest test)
    {
        if (action != "test") return;
        Destroy(marks);
        failed = !test.Passed;
        if (test.Passed)
        {
            BridgePanel.Passed(0, test.Message);
            return;
        }
        if (test.FailedRules == 0 || !board || BridgeMap.Active?.Id != id) return;
        string inspected = id;
        BridgePanel.Failed(test, () =>
        {
            if (board && inspected == id) BridgeServer.Send("test", inspected);
        });
        marks = new GameObject("Missing deck");
        red ??= new Material(Shader.Find("Sprites/Default")) { color = new Color(1, .04f, .02f, .54f) };
        for (int i = 1; i < test.Missing.Length; i += 2)
        {
            Vector3 start = test.Missing[i - 1], end = test.Missing[i];
            Vector3 center = (start + end) * .5f;
            float length = Vector3.Distance(start, end);
            if (length < .01f) continue;
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.GetComponent<Collider>().enabled = false;
            strip.transform.SetParent(marks.transform, false);
            strip.transform.SetPositionAndRotation(center + Vector3.up * .04f, Quaternion.LookRotation(end - start));
            strip.transform.localScale = new Vector3(2, .06f, length);
            strip.GetComponent<Renderer>().sharedMaterial = red;
            Caption(marks, center + Vector3.up * 1.5f, $"{length:0.#} m missing", new Color(1, .26f, .18f));
        }
    }

    private sealed class BankPrompt : MonoBehaviour, Hoverable, Interactable
    {
        internal BridgeSign Owner = null!;
        public string GetHoverName() => "Bridge test";
        public float GetHoverOffset() => 0;
        public string GetHoverText() => Localization.instance.Localize(
            "[<color=yellow><b>$KEY_Use</b></color>] " + (Owner.failed ? "Test again" : "Test bridge"));
        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (!hold && user == Player.m_localPlayer) BridgeServer.Send("test", Owner.id);
            return false;
        }
        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    }
}

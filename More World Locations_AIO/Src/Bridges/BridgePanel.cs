using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static More_World_Locations_AIO.DiceWindow;
using Object = UnityEngine.Object;

namespace More_World_Locations_AIO;

internal sealed class BridgePanel
{
    private static readonly Color Gold = new Color32(255, 165, 31, 255);
    private static readonly Color Yellow = new Color32(255, 224, 74, 255);
    private static readonly Color Green = new Color32(143, 224, 122, 255);
    private static readonly Color Red = new Color32(255, 122, 102, 255);
    private static readonly string[] Rules =
    {
        "No gap from bank to bank", "Floor at least 2 m wide",
        "Floor above the water", "Free space above the floor"
    };
    private static BridgePanel? result;
    internal static bool Visible => result != null && result.root;
    private readonly RectTransform root;
    private readonly List<Image> rows = new();
    private readonly int opened = Time.frameCount;
    private Button action = null!;
    private int selected = -1;

    private BridgePanel(Transform parent, string title, int width, int height, Color color)
    {
        root = Box(parent, title, width, height, true);
        Image shade = Box(root, "Shade", width - 12, height - 12).gameObject.AddComponent<Image>();
        shade.color = new Color32(20, 14, 12, 183);
        Label(root, 0, height / 2 - 46, width - 48, 56, 42, title).color = color;
    }

    private void ButtonAtBottom(string title, Action click)
    {
        action = ActionButton(root, 0, 54 - root.sizeDelta.y / 2, root.sizeDelta.x - 60, 62,
            () => click(), out TMP_Text caption);
        caption.text = title;
    }

    private static void Coin(Transform parent, float x, float y, int size = 34) =>
        Picture(parent, x, y, size, StoreGui.instance.m_coinPrefab.m_itemData.GetIcon());

    private static TMP_Text Line(Transform parent, float y, string text, int size = 29)
    {
        TMP_Text line = Label(parent, 0, y, 394, 43, size, text);
        line.alignment = TextAlignmentOptions.Left;
        return line;
    }

    internal static BridgePanel Browse(Transform parent, List<BridgeJob> jobs, Vector3 origin,
        Action<int> select, Action commit)
    {
        bool mine = jobs[0].Mine;
        int height = mine ? 552 : 220 + 63 * Math.Min(5, jobs.Count);
        BridgePanel panel = new(parent, mine ? "Your job" : "Bridge jobs", 470, height, Gold);
        RectTransform box = panel.root;
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0, .5f);
        box.anchoredPosition = new Vector2(24, 0);
        if (mine)
        {
            BridgeJob job = jobs[0];
            Line(box, 170, $"Length<pos=273>{job.Span:0} m");
            Line(box, 129, $"Distance<pos=273>{(global::Utils.DistanceXZ(origin, job.Center)):0} m");
            Line(box, 88, $"Pay<pos=273><color=#ffe04a>{job.Pay}</color>");
            Coin(box, 178, 88);
            Line(box, 31, "Your bridge needs").color = Gold;
            for (int i = 0; i < Rules.Length; i++) Line(box, -12 - 40 * i, Rules[i]);
        }
        else
        {
            Line(box, height / 2 - 96, "Length<pos=110>Distance<pos=295>Pay", 24).color = Color.white * .85f;
            for (int i = 0; i < jobs.Count; i++)
            {
                int index = i;
                BridgeJob job = jobs[i];
                RectTransform row = Box(box, "Job", 418, 58);
                Image fill = row.gameObject.AddComponent<Image>();
                panel.rows.Add(fill);
                Button pick = row.gameObject.AddComponent<Button>();
                pick.targetGraphic = fill;
                pick.navigation = new Navigation { mode = Navigation.Mode.None };
                pick.onClick.AddListener(() => select(index));
                float distance = global::Utils.DistanceXZ(origin, job.Center);
                Line(row, 0, $"{job.Span:0} m<pos=110>{distance:0} m");
                Label(row, 108, 0, 100, 44, 30, job.Pay.ToString()).color = Yellow;
                Coin(row, 177, 0);
            }
            if (jobs.Count > 5)
                box.gameObject.AddComponent<BridgeScroll>().Move = delta =>
                    select(Mathf.Clamp(panel.selected + delta, 0, jobs.Count - 1));
            panel.Select(0);
        }
        panel.ButtonAtBottom(mine ? "Give up job" : "Take job", commit);
        return panel;
    }

    internal void Select(int index)
    {
        if (selected == index || rows.Count == 0) return;
        selected = index;
        int first = Mathf.Clamp(index - 2, 0, Math.Max(0, rows.Count - 5));
        for (int i = 0; i < rows.Count; i++)
        {
            Image row = rows[i];
            row.gameObject.SetActive(i >= first && i < first + 5);
            row.rectTransform.anchoredPosition = new Vector2(0, root.sizeDelta.y / 2 - 148 - (i - first) * 63);
            row.color = i == index ? new Color32(217, 138, 44, 255) : new Color32(255, 255, 255, 18);
        }
    }

    internal void Dispose()
    {
        if (!root) return;
        root.gameObject.SetActive(false);
        Object.Destroy(root.gameObject);
    }

    internal static void Close()
    {
        result?.Dispose();
        result = null;
    }

    internal static void Failed(BridgeTest test, Action retry)
    {
        Close();
        result = new BridgePanel(StoreGui.instance.m_rootPanel.transform.parent, "Test failed", 560, 405, Red);
        result.root.anchoredPosition = new Vector2(0, -275);
        for (int i = 0; i < Rules.Length; i++)
        {
            bool bad = (test.FailedRules & (1 << i)) != 0;
            string text = i == 0 && test.Length > 0 ? $"Gap: {test.Length:0.#} m missing" : Rules[i];
            int y = 98 - i * 47;
            TMP_Text line = Line(result.root, y, text);
            if (bad) line.color = Red;
            // Draw the strokes with UI images so the marks work with the game's limited font.
            void Stroke(float x, float dy, float length, float angle)
            {
                Image stroke = Box(result!.root, "Mark", length, 5).gameObject.AddComponent<Image>();
                stroke.color = bad ? Red : Green;
                stroke.rectTransform.anchoredPosition = new Vector2(-226 + x, y + dy);
                stroke.transform.localRotation = Quaternion.Euler(0, 0, angle);
            }
            Stroke(bad ? 0 : -8, bad ? 0 : -4, bad ? 27 : 13, -45);
            Stroke(bad ? 0 : 4, 0, 27, 48);
        }
        ActionButton(result.root, 233, 157, 50, 46, Close, out TMP_Text dismiss, 26);
        dismiss.text = "×";
        result.ButtonAtBottom("Test again", () => { Close(); retry(); });
    }

    internal static void Passed(int amount, string reason = "")
    {
        Close();
        result = new BridgePanel(StoreGui.instance.m_rootPanel.transform.parent, "Test passed", 560, 334, Green);
        RectTransform box = result.root;
        box.anchoredPosition = new Vector2(280, -205);
        if (amount > 0)
        {
            Label(box, -31, 44, 250, 70, 58, "+" + amount).color = Yellow;
            Coin(box, 100, 44, 56);
        }
        if (amount == 0 && reason.Length > 0) Label(box, 0, 44, 505, 54, 27, reason).color = Gold;
        Label(box, 0, -27, 505, 50, 31, "The road is open again.");
        result.ButtonAtBottom("Close", Close);
    }

    internal static void HandleInput()
    {
        if (!Visible || result!.opened == Time.frameCount) return;
        if (!Player.m_localPlayer || Player.m_localPlayer.IsDead() || ZInput.GetKeyDown(KeyCode.Escape)
            || ZInput.GetButtonDown("JoyButtonB") || ZInput.GetButtonDown("Inventory"))
        {
            ControllerHints.Consume("JoyButtonB");
            ZInput.ResetButtonStatus("Inventory");
            Close();
        }
        else if (ZInput.GetButtonDown("JoyButtonA") || ZInput.GetKeyDown(KeyCode.Return))
        {
            ControllerHints.Consume("JoyButtonA");
            result.action.onClick.Invoke();
        }
    }
}

internal sealed class BridgeScroll : MonoBehaviour, IScrollHandler
{
    internal Action<int> Move = null!;
    public void OnScroll(PointerEventData data)
    {
        if (data.scrollDelta.y != 0) Move(data.scrollDelta.y < 0 ? 1 : -1);
        data.Use();
    }
}

// The built-in map selection sprite is square. Trace a circular border in the same UI canvas.
internal sealed class BridgeRing : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int i = 0; i <= 64; i++)
        {
            float angle = i * Mathf.PI / 32;
            Vector3 direction = new(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            mesh.AddVert(direction * 40, color, Vector2.zero);
            mesh.AddVert(direction * 43, color, Vector2.zero);
            if (i == 0) continue;
            int k = i * 2;
            mesh.AddTriangle(k - 2, k, k - 1);
            mesh.AddTriangle(k - 1, k, k + 1);
        }
    }
}

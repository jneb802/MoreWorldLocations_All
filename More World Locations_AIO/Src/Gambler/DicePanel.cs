using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace More_World_Locations_AIO;

internal sealed partial class DiceWindow
{
    private GameObject panel = null!;
    private GameObject info = null!, dice = null!;
    private RectTransform bar = null!, banner = null!;
    private Button low = null!, high = null!, all = null!;
    private readonly (int delta, Button button, TMP_Text label)[] steps = new (int, Button, TMP_Text)[4];
    private TMP_InputField stake = null!;
    private TMP_Text message = null!, wallet = null!, sum = null!;
    private TMP_Text lowText = null!, highText = null!, help = null!, exit = null!, betTitle = null!, dismiss = null!;
    private Image left = null!, right = null!;
    private static readonly Color Gold = new Color32(255, 208, 112, 255);
    private static readonly Sprite[] Faces = new Sprite[6];

    private static Sprite Face(int value)
    {
        if (Faces[value - 1]) return Faces[value - 1];
        Texture2D texture = new(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
        {
            int dx = x - 32, dy = y - 32;
            int u = Math.Abs(dx), v = Math.Abs(dy);
            bool Dot(int a, int b) => a * a + b * b <= 25;
            bool pip = value % 2 == 1 && Dot(u, v) ||
                       value >= 2 && (value >= 4 || dx * dy > 0) && Dot(u - 17, v - 17) ||
                       value == 6 && Dot(u - 17, v);
            bool corner = !Dot(Math.Max(0, u - 25), Math.Max(0, v - 25));
            texture.SetPixel(x, y, corner ? Color.clear : pip ? new Color32(53, 34, 23, 255) :
                new Color32(247, 222, 175, 255));
        }
        texture.Apply(false, true);
        return Faces[value - 1] = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));
    }

    internal static void Place(Transform item, float x, float y, float width, float height)
    {
        RectTransform rect = (RectTransform)item;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
    }

    internal static RectTransform Box(Transform parent, string name, float width, float height, bool wood = false)
    {
        RectTransform box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent, false);
        Place(box, 0, 0, width, height);
        if (wood)
        {
            Transform store = StoreGui.instance.m_rootPanel.transform;
            foreach (string part in new[] { "bkg", "border (1)" })
            {
                Transform source = store.Find(part);
                if (!source) continue;
                RectTransform layer = (RectTransform)Instantiate(source, box, false);
                layer.anchorMin = Vector2.zero;
                layer.anchorMax = Vector2.one;
                layer.offsetMin = layer.offsetMax = Vector2.zero;
                layer.gameObject.SetActive(true);
            }
        }
        return box;
    }

    internal static TMP_Text Label(Transform parent, float x, float y, float width, float height, float size, string text = "")
    {
        TMP_Text label = ControllerHints.CreateText(parent, "Label", size, TextAlignmentOptions.Center, true);
        Place(label.transform, x, y, width, height);
        label.enableAutoSizing = true;
        label.fontSizeMin = 15;
        label.fontSizeMax = size;
        label.text = text;
        return label;
    }

    internal static Image Picture(Transform parent, float x, float y, float size, Sprite sprite)
    {
        Image image = Box(parent, "Icon", size, size).gameObject.AddComponent<Image>();
        Place(image.transform, x, y, size, size);
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    internal static Button ActionButton(Transform parent, float x, float y, float width, float height,
        UnityAction action, out TMP_Text caption, float size = 30)
    {
        Button button = Instantiate(StoreGui.instance.m_buyButton, parent, false);
        Place(button.transform, x, y, width, height);
        button.transform.Find("gamepad_hint")?.gameObject.SetActive(false);
        foreach (TMP_Text original in button.GetComponentsInChildren<TMP_Text>(true))
            original.gameObject.SetActive(false);
        caption = Label(button.transform, 0, 0, width - 16, height - 10, size);
        caption.color = Gold;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        foreach (MonoBehaviour script in button.GetComponents<MonoBehaviour>())
        {
            if (script == button || script is Graphic) continue;
            script.enabled = false;
            Destroy(script);
        }
        button.interactable = true;
        button.gameObject.SetActive(true);
        return button;
    }

    private void Build()
    {
        Transform parent = StoreGui.instance.m_rootPanel.transform.parent;
        RectTransform root = Box(parent, "Razk", 0, 0);
        panel = root.gameObject;
        panel.SetActive(false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        bar = Box(root, "Bet", 1180, 200, true);
        Button Choice(int x, int side, string range, out TMP_Text title)
        {
            Button button = ActionButton(bar, x, 0, 294, 144, () => Roll(side), out title, 48);
            Place(title.transform, 0, 17, 278, 56);
            Label(button.transform, 0, -28, 278, 36, 28, Text(range));
            return button;
        }
        low = Choice(-419, 1, "lowrange", out lowText);
        high = Choice(419, 2, "highrange", out highText);
        void AddStep(int index, int x, int delta)
        {
            Button button = ActionButton(bar, x, 0, 82, 60, () => Step(delta), out TMP_Text label, 28);
            label.text = delta.ToString("+0;-0");
            steps[index] = (delta, button, label);
        }
        AddStep(0, -211, -100);
        AddStep(1, -119, -10);
        AddStep(2, 119, 10);
        AddStep(3, 211, 100);
        betTitle = Label(bar, 0, 60, 280, 36, 25);
        RectTransform field = Box(bar, "Amount", 140, 56);
        Image background = field.gameObject.AddComponent<Image>();
        background.color = new Color(0, 0, 0, .45f);
        TMP_Text amount = Label(field, 0, 0, 132, 48, 36);
        amount.textWrappingMode = TextWrappingModes.NoWrap;
        stake = field.gameObject.AddComponent<TMP_InputField>();
        stake.targetGraphic = background;
        stake.textViewport = field;
        stake.navigation = new Navigation { mode = Navigation.Mode.None };
        stake.textComponent = amount;
        stake.contentType = TMP_InputField.ContentType.IntegerNumber;
        stake.onValidateInput = (_, index, c) => c >= '0' && c <= '9' || index == 0 && c == '-' ? c : '\0';
        stake.characterLimit = 10;
        stake.onValueChanged.AddListener(value => SetBet(int.TryParse(value, out int n) ? Math.Max(0, n) : 0));
        stake.onEndEdit.AddListener(_ => stake.SetTextWithoutNotify(bet.ToString()));
        all = ActionButton(bar, -236, 134, 144, 56, () => SetBet(DiceGame.Limit(Coins)), out TMP_Text allText, 24);
        allText.text = Text("all");
        wallet = Label(bar, 0, -60, 480, 32, 24);
        wallet.color = Gold;
        ActionButton(bar, -456, 134, 268, 56, ToggleInfo, out help);
        ActionButton(bar, 500, 134, 180, 56, () => Close(), out exit, 24);

        banner = Box(root, "Result", 800, 82);
        banner.gameObject.AddComponent<Image>().color = new Color(0.09f, .05f, .02f, .9f);
        message = Label(banner, 0, 0, 768, 74, 36);
        message.color = Gold;
        dice = Box(bar, "Dice", 310, 90).gameObject;
        Place(dice.transform, 0, 150, 310, 90);
        left = Picture(dice.transform, -98, 0, 82, Face(1));
        right = Picture(dice.transform, 0, 0, 82, Face(1));
        sum = Label(dice.transform, 107, 0, 112, 80, 48);
        BuildInfo(root);
        Fit();
    }

    private void BuildInfo(Transform root)
    {
        RectTransform rules = Box(root, "Rules", 1040, 624, true);
        info = rules.gameObject;
        void Line(float x, float y, float width, float height, float size, string text, Color color)
        {
            TMP_Text label = Label(rules, x + width / 2, y, width, height, size, text);
            label.alignment = TextAlignmentOptions.Left;
            label.color = color;
        }
        Line(-468, 251, 936, 54, 43, Text("info"), Gold);
        float row = 193;
        foreach (string line in Text("rules").Split('\n'))
        {
            Line(-468, row, 936, 35, 23, line, Color.white);
            row -= 34.5f;
        }
        Line(-468, -6, 210, 35, 28, Text("examples"), Gold);
        RectTransform divider = Box(rules, "Divider", 718, 2);
        divider.anchoredPosition = new Vector2(109, -7);
        Image rule = divider.gameObject.AddComponent<Image>();
        rule.color = new Color(1, .82f, .44f, .35f);
        rule.raycastTarget = false;
        Line(-468, -51, 936, 32, 25, Text("example", 20), Color.white);
        Example(-468, 2, 3, Text("low") + "   " + Text("lowrange"));
        Example(-144, 3, 4, "7");
        Example(180, 5, 6, Text("high") + "   " + Text("highrange"));
        ActionButton(rules, 0, -262, 240, 56, ToggleInfo, out dismiss, 26);

        void Example(int x, int a, int b, string range)
        {
            Picture(rules, x + 31, -115, 62, Face(a));
            Picture(rules, x + 103, -115, 62, Face(b));
            Line(x + 152, -115, 110, 45, 36, "= " + (a + b), Color.white);
            Line(x, -171, 300, 30, 24, range, Gold);
            Line(x, -201, 300, 30, 24, Text("get", DiceGame.Pay(20, 1, a + b)), Gold);
        }
    }

    private void Fit()
    {
        Rect area = ((RectTransform)panel.transform).rect;
        float scale = Mathf.Min(1f, Mathf.Min(area.width / 1240, area.height / 1080));
        bar.localScale = banner.localScale = info.transform.localScale = Vector3.one * scale;
        bar.anchoredPosition = Vector2.up * (126 * scale - area.height / 2);
        banner.anchoredPosition = Vector2.up * (area.height / 2 - 74 * scale);
        ((RectTransform)info.transform).anchoredPosition = Vector2.up * (86 * scale);
    }

    private static string Text(string key, params object[] values) =>
        string.Format(Localization.instance.Localize("$razk_" + key), values);

    private void Refresh()
    {
        lastCoins = Coins;
        pad = ZInput.IsGamepadActive();
        string Hint(string glyph) => pad ? Localization.instance.Localize(glyph) + "  " : "";
        wallet.text = Text("wallet", lastCoins);
        if (!stake.isFocused) stake.SetTextWithoutNotify(bet.ToString());
        stake.interactable = !Busy && !failed;
        all.interactable = stake.interactable && DiceGame.Limit(lastCoins) > 0;
        betTitle.text = Hint(ControllerHints.DPadLeft) + Text("bet") +
            (pad ? "  " + Localization.instance.Localize(ControllerHints.DPadRight) : "");
        help.text = Hint(ControllerHints.ButtonY) + Text("help");
        exit.text = Hint(ControllerHints.ButtonB) + Text("close");
        dismiss.text = Hint(ControllerHints.ButtonY) + Text("close");
        lowText.text = Hint(ControllerHints.LeftBumper) + Text("low");
        highText.text = Hint(ControllerHints.RightBumper) + Text("high");
        low.interactable = high.interactable = CanBet;
        foreach ((int delta, Button button, TMP_Text label) in steps)
        {
            button.interactable = stake.interactable && DiceGame.Step(bet, delta, lastCoins).HasValue;
            label.color = button.interactable ? Gold : Color.gray;
        }
        bool over = result != null && !Paid && !failed;
        dice.SetActive(over && result!.First != 0);
        string currency = Localization.instance.Localize(Currency);
        if (over)
        {
            DiceRound r = result!;
            if (dice.activeSelf)
            {
                left.sprite = Face(r.First);
                right.sprite = Face(r.Second);
                sum.text = "= " + (r.First + r.Second);
            }
            message.text = Text(!dice.activeSelf ? "refund" : r.Payout == 0 ? "wrong" :
                r.First + r.Second == 7 ? "seven" : "right", r.Payout == 0 ? r.Bet : r.Payout, currency);
        }
        else message.text = failed ? Text("retry") : Busy ? Text("listen") :
            !Gambler.Enabled ? Text("off") : lastCoins < 2 ? Text("flat", 2, currency) :
            lastCoins < bet ? Text("short", bet, currency) :
            !DiceGame.Valid(bet, lastCoins) ? Text("even") : Text("prompt");
    }
}

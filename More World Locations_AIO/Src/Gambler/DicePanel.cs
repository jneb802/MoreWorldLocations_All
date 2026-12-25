using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace More_World_Locations_AIO;

internal sealed partial class DiceWindow
{
    private GameObject panel = null!;
    private Button roll = null!;
    private TMP_Text message = null!, purse = null!, wallet = null!, caption = null!;
    private Image cup = null!, left = null!, right = null!;
    private readonly TMP_Text[] payouts = new TMP_Text[3];
    private GameObject[] selected = null!;
    private Button[] choices = null!;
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

    private static void Place(Transform item, float x, float y, float width, float height)
    {
        RectTransform rect = (RectTransform)item;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
    }

    private static TMP_Text Style(TMP_Text label, float size)
    {
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 11;
        label.fontSizeMax = size;
        label.raycastTarget = false;
        label.gameObject.SetActive(true);
        return label;
    }

    private TMP_Text Label(float y, float height, float size = 19)
    {
        TMP_Text label = Instantiate(StoreGui.instance.m_coinText, panel.transform);
        Place(label.transform, 0, y, 298, height);
        label.color = Color.white;
        return Style(label, size);
    }

    private Image Picture(float x, float y, float size, Sprite sprite)
    {
        Image image = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(panel.transform, false);
        Place(image.transform, x, y, size, size);
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private static void Bind(Button button, UnityAction action)
    {
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        foreach (MonoBehaviour script in button.GetComponents<MonoBehaviour>())
        {
            if (script == button || script is Graphic) continue;
            script.enabled = false;
            Destroy(script);
        }
    }

    private void Build()
    {
        if (panel) Destroy(panel);
        StoreGui store = StoreGui.instance;
        panel = Instantiate(store.m_rootPanel, store.m_rootPanel.transform.parent);
        panel.SetActive(false);
        Place(panel.transform, 0, 0, 320, 586);
        foreach (Transform child in panel.transform)
        {
            if (child.name is "bkg" or "border (1)" or "topic" or "BuyButton" or "coins") continue;
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        panel.transform.Find("bkg").gameObject.SetActive(true);
        Transform title = panel.transform.Find("topic");
        Place(title, 0, 260, 290, 42);
        Style(title.GetComponentInChildren<TMP_Text>(true), 32).text = Text("name");
        if (ZInput.IsGamepadActive())
        {
            TMP_Text hints = Label(-317, 36, 17);
            hints.text = Localization.instance.Localize(ControllerHints.Glyphs(
                ControllerHints.DPadUp, ControllerHints.DPadDown, "$razk_side",
                ControllerHints.DPadLeft, ControllerHints.DPadRight, "$razk_bet", ControllerHints.ButtonB, "$razk_close"));
        }
        Transform coins = panel.transform.Find("coins");
        Place(coins, 0, -172, 160, 30);
        Place(coins.Find("coin icon"), -52, 0, 30, 30);
        wallet = Style(coins.GetComponentInChildren<TMP_Text>(true), 20);
        Place(wallet.transform, 16, 0, 112, 28);
        roll = panel.transform.Find("BuyButton").GetComponent<Button>();
        Place(roll.transform, 0, -246, 280, 48);
        Bind(roll, Roll);
        roll.transform.Find("gamepad_hint").gameObject.SetActive(false);
        caption = Style(roll.GetComponentInChildren<TMP_Text>(true), 20);

        cup = Picture(0, 197, 76, ObjectDB.instance.GetItemPrefab("Tankard").GetComponent<ItemDrop>().m_itemData.GetIcon());
        left = Picture(-37, 197, 60, Face(1));
        right = Picture(37, 197, 60, Face(1));
        message = Label(125, 60);
        for (int i = 0; i < payouts.Length; i++)
        {
            payouts[i] = Label(-106, 50);
            Place(payouts[i].transform, 98 * (i - 1), -106, 94, 50);
        }
        purse = Label(-204, 28);
        selected = new GameObject[bets.Length + 2];
        choices = new Button[selected.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            int slot = i;
            GameObject row = Instantiate(store.m_listElement, panel.transform);
            foreach (Transform child in row.transform)
                if (child.name is not ("bkg" or "selected" or "name")) child.gameObject.SetActive(false);
            row.transform.Find("bkg").GetComponent<Image>().raycastTarget = true;
            float width = i < 2 ? 292 : 292f / bets.Length;
            float x = i < 2 ? 0 : -146 + width * (i - 1.5f);
            Place(row.transform, x, i < 2 ? 70 - 48 * i : -49, width - 4, 44);
            Transform nameLabel = row.transform.Find("name");
            Place(nameLabel, 0, 0, width - 10, 38);
            Style(nameLabel.GetComponent<TMP_Text>(), 20).text =
                i < 2 ? Text(i == 0 ? "low" : "high") : bets[i - 2].ToString();
            selected[i] = row.transform.Find("selected").gameObject;
            Place(selected[i].transform, 0, 0, width - 4, 44);
            choices[i] = row.GetComponent<Button>();
            Bind(choices[i], () => Choose(slot < 2 ? slot + 1 : side, slot < 2 ? index : slot - 2));
            row.SetActive(true);
        }
    }

    private static string Text(string key, params object[] values) =>
        string.Format(Localization.instance.Localize("$razk_" + key), values);

    private void Refresh()
    {
        lastCoins = Coins;
        wallet.text = lastCoins.ToString();
        purse.text = Text("purse", Math.Max(0, free));
        payouts[0].text = Text("payright", Bet * 2);
        payouts[1].text = Text("payseven", Bet / 2);
        payouts[2].text = Text("paywrong", 0);
        string currency = Localization.instance.Localize(Currency);
        bool over = result != null && !Paid;
        bool dice = over && result!.First != 0;
        cup.gameObject.SetActive(!dice);
        if (!Paid) cup.transform.localRotation = Quaternion.identity;
        left.gameObject.SetActive(dice);
        right.gameObject.SetActive(dice);
        for (int i = 0; i < choices.Length; i++)
        {
            selected[i].SetActive(i < 2 ? side == i + 1 : index == i - 2);
            choices[i].interactable = !Busy && !failed && (i < 2 || bets[i - 2] <= Math.Min(lastCoins, free));
        }
        string state = failed ? "retry" : Busy ? "rolling" : !Gambler.Enabled || bets.Length == 0 ? "off" :
            free < bets[0] ? "empty" : lastCoins < bets[0] ? "few" :
            lastCoins < Bet || free < Bet ? "less" : side == 0 ? "choose" : over ? "again" : "roll";
        roll.interactable = state is "roll" or "again";
        caption.text = (ZInput.IsGamepadActive() ? Localization.instance.Localize(ControllerHints.ButtonA) + " " : "") +
                       Text(state, Bet, currency);
        if (failed) message.text = Text("retry");
        else if (over)
        {
            DiceRound r = result!;
            if (dice)
            {
                left.sprite = Face(r.First);
                right.sprite = Face(r.Second);
            }
            message.text = Text(!dice ? "refund" : r.Payout == 0 ? "wrong" : r.First + r.Second == 7 ? "seven" : "right",
                r.First, r.Second, r.First + r.Second, r.Payout, currency, r.Bet);
        }
        else if (Paid) message.text = Text("listen");
        else if (Busy) message.text = Text("prompt");
        else if (state == "empty") message.text = Text("morning");
        else if (state == "few") message.text = Text("flat", bets[0], currency);
        else if (state == "less") message.text = Text(lastCoins < Bet ? "short" : "small", Bet, currency);
        else message.text = Text(side == 0 ? "prompt" : side == 1 ? "saylow" : "sayhigh");
    }
}

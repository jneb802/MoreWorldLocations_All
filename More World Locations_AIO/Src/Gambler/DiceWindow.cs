using System;
using UnityEngine;
using HarmonyLib;

namespace More_World_Locations_AIO;

internal sealed partial class DiceWindow : MonoBehaviour
{
    private static DiceWindow? current;
    internal static bool Visible => current && current!.panel.activeInHierarchy;
    private Gambler npc = null!;
    private Player player = null!;
    private string key = "";
    private string token = "";
    private float deadline;
    private int bet;
    private int rollFrame = -1;
    private DiceRound? result;
    private bool failed;
    private int lastCoins;
    private int opened;
    private bool walking;
    private bool pad;
    private bool CanBet => !Busy && !failed && Gambler.Enabled && DiceGame.Valid(bet, lastCoins);
    private bool Busy => token.Length > 0 || Paid;
    private string Marker => player.m_customData.TryGetValue(key, out string value) ? value : "";
    private bool Paid => Marker.StartsWith("paid:", StringComparison.Ordinal);
    private static ItemDrop Coin => StoreGui.instance.m_coinPrefab;
    private static string Currency => Coin.m_itemData.m_shared.m_name;
    private int Coins => player.GetInventory().CountItems(Currency);

    internal static void Open(Gambler npc)
    {
        if (!GameCamera.instance || GameCamera.InFreeFly()) return;
        if (!current) current = StoreGui.instance.gameObject.AddComponent<DiceWindow>();
        current!.Show(npc);
    }

    private void Show(Gambler host)
    {
        npc = host;
        player = Player.m_localPlayer;
        key = "MWL_Razk_" + ZNet.instance.GetWorldUID();
        bet = Math.Min(20, DiceGame.Limit(Coins));
        failed = false;
        result = null;
        token = "";
        if (!panel) Build();
        panel!.SetActive(true);
        if (Chat.instance) Chat.instance.ClearNpcText(host.gameObject);
        info.SetActive(DiceGame.FirstVisit(player.m_customData));
        opened = Time.frameCount;
        walking = Moving();
        player.m_autoRun = false;
        player.m_moveDir = Vector3.zero;
        player.m_onDamaged += Damaged;
        BeginView();
        if (DiceGame.Pending(Marker, out string id, out int paid)) Send(id, paid, 0, 0);
        else Refresh();
    }

    private void Send(string id, int amount, int side, int coins)
    {
        token = id;
        deadline = Time.unscaledTime + 10;
        Refresh();
        ZRoutedRpc.instance.InvokeRoutedRPC(DiceServer.Request, token, amount, side, coins);
    }

    internal static void Answer(string request, DiceRound? round)
    {
        if (!current || current!.token != request || !current.player || current.player != Player.m_localPlayer) return;
        current.Receive(round);
    }

    private void Receive(DiceRound? round)
    {
        token = "";
        if (round == null || !DiceGame.CanCollect(Marker, round, player.IsDead() || player.GetHealth() <= 0))
        {
            failed = true;
            if (Visible) Refresh();
            return;
        }
        result = round;
        ItemDrop.ItemData stack = Coin.m_itemData.Clone();
        stack.m_dropPrefab = Coin.gameObject;
        stack.m_worldLevel = Game.m_worldLevel;
        bool dropping = false;
        if (!Transfer("", () => DiceGame.Deliver(result.Payout, stack.m_shared.m_maxStackSize, amount =>
        {
            ItemDrop.ItemData item = stack.Clone();
            item.m_stack = amount;
            return player.GetInventory().AddItem(item) ? 0 : item.m_stack;
        }, left =>
        {
            dropping = true;
            ItemDrop.DropItem(stack, left, player.transform.position + Vector3.up * 0.5f, Quaternion.identity);
        }), () => dropping)) return;
        bet = Math.Min(round.Bet, DiceGame.Limit(Coins));
        if (Visible)
        {
            Refresh();
            if (npc && round.First != 0) npc.Result(round);
        }
    }

    private bool Transfer(string marker, Action change, Func<bool>? dropping = null)
    {
        try
        {
            DiceGame.Transfer(player.m_customData, key, marker, () => Coins, change, dropping ?? (() => false));
            return true;
        }
        catch (Exception error)
        {
            failed = true;
            Debug.LogError($"MWL Razk transfer failed: {error}");
            if (Visible) Refresh();
            return false;
        }
    }

    private void Damaged(float amount, Character attacker)
    {
        if (amount > 0) Close(true);
    }

    private void OnDisable() => Close(true);

    private void Close(bool immediate = false)
    {
        if (immediate) EndView();
        if (player) player.m_onDamaged -= Damaged;
        if (!panel || !panel.activeSelf) return;
        panel.SetActive(false);
    }

    private static bool Moving() => ZInput.GetButton("Forward") || ZInput.GetButton("Backward") ||
        ZInput.GetButton("Left") || ZInput.GetButton("Right") || ZInput.GetJoyLeftStick().sqrMagnitude > .16f;

    private bool Interrupted() => !npc || !npc.isActiveAndEnabled || !player || player != Player.m_localPlayer ||
        player.IsDead() || player.IsTeleporting() || player.InCutscene() || Menu.IsActive() ||
        Console.IsVisible() || (Chat.instance && Chat.instance.HasFocus()) || Minimap.IsOpen() ||
        !GameCamera.instance || GameCamera.InFreeFly() ||
        Vector3.Distance(player.transform.position, npc.transform.position) > 5f;

    private void LateUpdate()
    {
        if (!viewing) return;
        if (Interrupted() || !panel || (panel.activeSelf && !Visible))
        {
            Close(true);
            return;
        }
        if (Visible)
        {
            bool moving = Moving();
            if (Time.frameCount != opened && (ZInput.GetKeyDown(KeyCode.Escape) ||
                !stake.isFocused && (moving && !walking || ZInput.GetButtonDown("Use")) ||
                ZInput.GetButtonDown("JoyUse") || ZInput.GetButtonDown("JoyMenu")))
                Close();
            walking = moving;
        }
        BlendView();
        if (!Visible) return;
        // Hud.UpdateCrosshair sets both values again on the next game update.
        if (Hud.instance)
        {
            Hud.instance.m_hoverName.text = "";
            Hud.instance.m_crosshair.color = Color.clear;
        }
        Fit();
        if (token.Length > 0 && Time.unscaledTime >= deadline)
        {
            token = "";
            failed = true;
            Refresh();
        }
        if (Coins != lastCoins || pad != ZInput.IsGamepadActive() || low.interactable != CanBet) Refresh();
    }

    private void Roll(int choice)
    {
        if (!Visible || info.activeSelf || Interrupted() || failed || !Gambler.Enabled) return;
        int coins = Coins;
        if (!DiceGame.CanStart(bet, coins, Busy, rollFrame, Time.frameCount)) return;
        rollFrame = Time.frameCount;
        result = null;
        string id = Guid.NewGuid().ToString("N");
        int amount = bet;
        if (!Transfer(DiceGame.Payment(id, amount), () => player.GetInventory().RemoveItem(Currency, amount))) return;
        Send(id, amount, choice, coins);
        npc.ThrowDice();
    }

    private void Step(int delta) => SetBet(delta == 0 ? DiceGame.Limit(Coins) : DiceGame.Step(bet, delta, Coins));

    private void SetBet(int amount)
    {
        if (info.activeSelf || Busy || failed) return;
        bet = amount;
        result = null;
        Refresh();
    }

    private void ToggleInfo() => info.SetActive(!info.activeSelf);

    internal static void HandleInput()
    {
        if (!Visible || current!.opened == Time.frameCount || current.Interrupted()) return;
        ZInput.ResetButtonStatus("Inventory");
        bool Press(string button)
        {
            if (!ZInput.GetButtonDown(button)) return false;
            ControllerHints.Consume(button);
            return true;
        }
        if (Press("JoyButtonB")) current.Close();
        else if (Press("JoyButtonY") || ZInput.GetKeyDown(KeyCode.F1)) current.ToggleInfo();
        else if (current.info.activeSelf)
        {
            if (ZInput.GetKeyDown(KeyCode.Return)) current.ToggleInfo();
        }
        else if (Press("JoyDPadLeft") || !current.stake.isFocused && ZInput.GetKeyDown(KeyCode.LeftArrow)) current.Step(-1);
        else if (Press("JoyDPadRight") || !current.stake.isFocused && ZInput.GetKeyDown(KeyCode.RightArrow)) current.Step(1);
        else if (Press("JoyTabLeft")) current.Roll(1);
        else if (Press("JoyTabRight")) current.Roll(2);
    }
}

[HarmonyPatch(typeof(KeyHints), nameof(KeyHints.UpdateHints))]
internal static class DiceKeyHints
{
    private static bool Prefix(KeyHints __instance)
    {
        if (!DiceWindow.Visible) return true;
        __instance.DisableAll();
        return false;
    }
}

[HarmonyPatch(typeof(PlayerController), "TakeInput")]
internal static class DiceControls
{
    private static void Postfix(PlayerController __instance, ref bool __result)
    {
        if (DiceWindow.Visible && __instance.m_character == Player.m_localPlayer) __result = false;
    }
}

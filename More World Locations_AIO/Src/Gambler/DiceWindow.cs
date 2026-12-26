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
    private int[] bets = Array.Empty<int>();
    private int index;
    private int side;
    private DiceRound? result;
    private float reveal;
    private bool failed;
    private int lastCoins;
    private int opened;
    private bool walking;
    private bool pad;
    private bool CanBet => !Busy && !failed && Gambler.Enabled && bets.Length > 0 && lastCoins >= Bet;
    private bool Busy => token.Length > 0 || Paid;
    private int Bet => bets.Length == 0 ? 0 : bets[index];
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
        bets = DiceGame.Bets(BepinexConfigs.Bets.Value);
        index = DiceGame.LimitBet(bets, Array.IndexOf(bets, 20), Coins);
        side = 0;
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
        if (Paid) Send(0);
        else Refresh();
    }

    private void Send(int bet)
    {
        if (Paid && !SaveCharacter()) return;
        token = Guid.NewGuid().ToString("N");
        deadline = Time.unscaledTime + 10;
        Refresh();
        ZRoutedRpc.instance.InvokeRoutedRPC(DiceServer.Request, token, Marker, bet, side);
    }

    internal static void Answer(string request, DiceRound? round)
    {
        if (!current || current!.token != request || !current.player || current.player != Player.m_localPlayer) return;
        current.Receive(round);
    }

    private void Receive(DiceRound? round)
    {
        token = "";
        if (round == null)
        {
            failed = true;
            if (Visible) Refresh();
            return;
        }
        if (round.Settled)
        {
            if (Marker != DiceGame.Payment(round)) return;
            result = round;
            side = round.Side;
            int match = Array.IndexOf(bets, round.Bet);
            if (match >= 0) index = match;
            reveal = Time.unscaledTime + 1.4f;
            Collect();
        }
        else if (Visible && !Paid && !player.IsDead() && round.Bet == Bet && round.Side == side && Coins >= Bet)
        {
            if (!Transfer(DiceGame.Payment(round), () => player.GetInventory().RemoveItem(Currency, round.Bet))) return;
            Send(0);
            return;
        }
        if (Visible) Refresh();
    }

    private void Collect()
    {
        if (failed || result == null || !DiceGame.CanCollect(Marker, result, player.IsDead() || player.GetHealth() <= 0, Visible, reveal - Time.unscaledTime)) return;
        ItemDrop.ItemData stack = Coin.m_itemData.Clone();
        stack.m_dropPrefab = Coin.gameObject;
        stack.m_worldLevel = Game.m_worldLevel;
        bool dropping = false;
        if (!Transfer(result.Id, () => DiceGame.Deliver(result.Payout, stack.m_shared.m_maxStackSize, amount =>
        {
            ItemDrop.ItemData item = stack.Clone();
            item.m_stack = amount;
            return player.GetInventory().AddItem(item) ? 0 : item.m_stack;
        }, left =>
        {
            dropping = true;
            ItemDrop.DropItem(stack, left, player.transform.position + Vector3.up * 0.5f, Quaternion.identity);
        }), () => dropping)) return;
        SaveCharacter();
        if (Visible) Refresh();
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
            Debug.LogError($"MWL Razk transfer failed for {player.GetPlayerID()}, round {marker}, marker {Marker}, payout {result?.Payout}: {error}");
            SaveCharacter();
            if (Visible) Refresh();
            return false;
        }
    }

    private bool SaveCharacter()
    {
        // Saving the character resets the host's world autosave timer too.
        Game game = Game.instance;
        float timer = game.m_saveTimer;
        try
        {
            game.SavePlayerProfile(false);
            return true;
        }
        catch (Exception error)
        {
            Debug.LogError($"MWL Razk could not save the character: {error}");
            failed = true;
            if (Visible) Refresh();
            return false;
        }
        finally
        {
            game.m_saveTimer = timer;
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
        if (player && player == Player.m_localPlayer) Collect();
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
            if (Time.frameCount != opened && (ZInput.GetKeyDown(KeyCode.Escape) || moving && !walking ||
                ZInput.GetButtonDown("Use") || ZInput.GetButtonDown("JoyUse") || ZInput.GetButtonDown("JoyMenu")))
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
        if (result != null && Paid) Collect();
        if (Coins != lastCoins || pad != ZInput.IsGamepadActive() || low.interactable != CanBet) Refresh();
    }

    private void Roll(int choice)
    {
        if (!Visible || info.activeSelf || Interrupted() || !CanBet || Coins < Bet) return;
        side = choice;
        result = null;
        Send(Bet);
    }

    private void Step(int delta)
    {
        if (info.activeSelf || Busy || failed) return;
        int next = DiceGame.LimitBet(bets, index + delta, Coins);
        if (next == index) return;
        index = next;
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
        else if (Press("JoyDPadLeft") || ZInput.GetKeyDown(KeyCode.LeftArrow)) current.Step(-1);
        else if (Press("JoyDPadRight") || ZInput.GetKeyDown(KeyCode.RightArrow)) current.Step(1);
        else if (Press("JoyTabLeft") || ZInput.GetKeyDown(KeyCode.Alpha1)) current.Roll(1);
        else if (Press("JoyTabRight") || ZInput.GetKeyDown(KeyCode.Alpha2)) current.Roll(2);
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

using System;
using UnityEngine;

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
    private long free;
    private DiceRound? result;
    private float reveal;
    private bool failed;
    private int lastCoins;
    private bool Busy => token.Length > 0 || Paid;
    private int Bet => bets.Length == 0 ? 0 : bets[index];
    private string Marker => player.m_customData.TryGetValue(key, out string value) ? value : "";
    private bool Paid => Marker.StartsWith("paid:", StringComparison.Ordinal);
    private static ItemDrop Coin => StoreGui.instance.m_coinPrefab;
    private static string Currency => Coin.m_itemData.m_shared.m_name;
    private int Coins => player.GetInventory().CountItems(Currency);

    internal static void Open(Gambler npc)
    {
        if (!current) current = StoreGui.instance.gameObject.AddComponent<DiceWindow>();
        current!.Show(npc);
    }

    private void Show(Gambler host)
    {
        npc = host;
        player = Player.m_localPlayer;
        key = "MWL_Razk_" + ZNet.instance.GetWorldUID();
        bets = DiceGame.Bets(BepinexConfigs.Bets.Value);
        index = Math.Max(0, Array.IndexOf(bets, 20));
        side = 0;
        failed = false;
        result = null;
        free = 0;
        Build();
        panel.SetActive(true);
        Send(0);
    }

    private void Send(int bet)
    {
        if (Paid && !SaveCharacter()) return;
        token = Guid.NewGuid().ToString("N");
        deadline = Time.unscaledTime + 10;
        Refresh();
        ZRoutedRpc.instance.InvokeRoutedRPC(DiceServer.Request, token, Marker, bet, side);
    }

    internal static void Answer(string request, long balance, DiceRound? round)
    {
        if (!current || current!.token != request || !current.player || current.player != Player.m_localPlayer) return;
        current.Receive(balance, round);
    }

    private void Receive(long balance, DiceRound? round)
    {
        token = "";
        free = balance;
        if (round == null)
        {
            failed = balance < 0 || Paid || (side != 0 && balance >= Bet);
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
        if (failed || result == null || !DiceGame.CanCollect(Marker, result, player.IsDead(), Visible, reveal - Time.unscaledTime)) return;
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

    private void Close()
    {
        panel.SetActive(false);
        if (player && player == Player.m_localPlayer) Collect();
    }

    private void LateUpdate()
    {
        if (!Visible) return;
        if (!npc || !player || player != Player.m_localPlayer || player.IsDead() ||
            Vector3.Distance(player.transform.position, npc.transform.position) > 5f || ZInput.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }
        if (token.Length > 0 && Time.unscaledTime >= deadline)
        {
            token = "";
            failed = true;
            Refresh();
        }
        if (Paid && result != null)
        {
            cup.transform.localRotation = Quaternion.Euler(0, 0, 16 * Mathf.Sin(Time.unscaledTime * 23));
            Collect();
        }
        if (Coins != lastCoins) Refresh();
    }

    private void Roll()
    {
        if (!Visible || Busy || !roll.interactable) return;
        result = null;
        Send(Bet);
    }

    private void Choose(int choice, int selection)
    {
        if (Busy || failed || bets.Length == 0) return;
        side = choice;
        index = selection;
        result = null;
        Refresh();
    }

    internal static void HandleInput()
    {
        if (!Visible) return;
        ZInput.ResetButtonStatus("Inventory");
        ZInput.ResetButtonStatus("JoyButtonY");
        if (ZInput.GetButtonDown("JoyButtonB"))
        {
            ControllerHints.Consume("JoyButtonB");
            current!.Close();
        }
        else if (ZInput.GetButtonDown("JoyButtonA"))
        {
            ControllerHints.Consume("JoyButtonA");
            current!.Roll();
        }
        else if (ZInput.GetButtonDown("JoyDPadUp")) current!.Choose(1, current.index);
        else if (ZInput.GetButtonDown("JoyDPadDown")) current!.Choose(2, current.index);
        else if (ZInput.GetButtonDown("JoyDPadLeft")) current!.Choose(current.side, Math.Max(0, current.index - 1));
        else if (ZInput.GetButtonDown("JoyDPadRight")) current!.Choose(current.side, Math.Min(current.bets.Length - 1, current.index + 1));
    }
}

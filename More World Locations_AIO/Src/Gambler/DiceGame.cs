using System;
using System.Collections.Generic;

namespace More_World_Locations_AIO;

internal sealed class DiceRound
{
    public string Id = "";
    public int Bet;
    public int Side;
    public int First;
    public int Second;
    public int Payout;
}

internal sealed class DiceGame
{
    // One reply per character, only for reconnects in this world session.
    private readonly Dictionary<long, DiceRound> last = new();

    public static int Limit(int coins) => Math.Max(0, Math.Min(coins, int.MaxValue / 2)) & ~1;
    public static bool Valid(int bet, int coins) => bet > 0 && bet % 2 == 0 && bet <= Limit(coins);

    public static bool CanStart(int bet, int coins, bool busy, int lastFrame, int frame) =>
        !busy && lastFrame != frame && Valid(bet, coins);

    private static readonly int[] Steps = { 1, 2, 5 };

    public static int Step(int bet, int direction, int coins)
    {
        int limit = Limit(coins);
        int previous = Math.Min(2, limit);
        if (bet < 2) return previous;
        for (long scale = 10; scale <= limit; scale *= 10)
        foreach (int factor in Steps)
        {
            long step = scale * factor;
            if (step >= bet && direction < 0) return previous;
            if (step > limit) return limit;
            if (step > bet) return (int)step;
            previous = (int)step;
        }
        return direction < 0 ? previous : limit;
    }

    public static bool FirstVisit(Dictionary<string, string> data)
    {
        const string key = "MWL_Razk_RulesSeen";
        if (data.ContainsKey(key)) return false;
        data[key] = "1";
        return true;
    }

    public static int Pay(int bet, int side, int total) =>
        total == 7 ? bet / 2 : (total < 7 ? 1 : 2) == side ? 2 * bet : 0;

    public DiceRound? Roll(long player, string id, int bet, int side, int coins, Func<int> die)
    {
        if (!Guid.TryParseExact(id, "N", out _) || !Valid(bet, coins) || side is not (1 or 2)) return null;
        if (last.TryGetValue(player, out DiceRound? old) && old.Id == id)
            return old.Bet == bet && old.Side == side ? old : null;
        DiceRound round = new() { Id = id, Bet = bet, Side = side, First = die(), Second = die() };
        round.Payout = Pay(bet, side, round.First + round.Second);
        return last[player] = round;
    }

    // Never roll a second time. Refund a stake if the request did not arrive or the server restarted.
    public DiceRound? Recover(long player, string id, int bet)
    {
        if (!Guid.TryParseExact(id, "N", out _) || !Valid(bet, bet)) return null;
        return last.TryGetValue(player, out DiceRound? old) && old.Id == id && old.Bet == bet
            ? old : new DiceRound { Id = id, Bet = bet, Payout = bet };
    }

    public static string Payment(string id, int bet) => $"paid:{id}:{bet}";

    public static bool Pending(string marker, out string id, out int bet)
    {
        string[] parts = marker.Split(':');
        id = parts.Length == 3 ? parts[1] : "";
        bet = 0;
        return parts.Length == 3 && parts[0] == "paid" && Guid.TryParseExact(id, "N", out _) &&
               int.TryParse(parts[2], out bet) && Valid(bet, bet);
    }

    public static bool CanCollect(string marker, DiceRound round, bool dead) =>
        !dead && marker == Payment(round.Id, round.Bet);

    // Mark first because inventory callbacks can throw after the mutation.
    // Roll back only when we know that nothing moved.
    public static void Transfer(Dictionary<string, string> data, string key, string marker,
        Func<int> coins, Action transfer, Func<bool> externalChange)
    {
        data.TryGetValue(key, out string? previous);
        int before = coins();
        if (marker.Length == 0) data.Remove(key);
        else data[key] = marker;
        try { transfer(); }
        catch
        {
            if (!externalChange() && coins() == before) data[key] = previous ?? "";
            throw;
        }
    }

    public static void Deliver(int payout, int stackSize, Func<int, int> insert, Action<int> drop)
    {
        while (payout > 0)
        {
            int amount = Math.Min(payout, stackSize);
            int left = insert(amount);
            if (left > 0) drop(left);
            payout -= amount;
        }
    }
}

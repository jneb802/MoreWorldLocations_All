using System;
using System.Collections.Generic;
using System.Linq;

namespace More_World_Locations_AIO;

internal sealed class DiceRound
{
    public string Id = Guid.NewGuid().ToString("N");
    public long Expires;
    public int Bet;
    public int Side;
    public int First;
    public int Second;
    public int Payout;
    public bool Settled;
}

internal sealed class DiceGame
{
    public int Day = -1;
    public long Purse;
    public Dictionary<long, DiceRound> Rounds = new();

    public static int[] Bets(string list) => list.Split(',')
        .Select(value => int.TryParse(value, out int n) ? n : 0)
        .Where(n => n > 0 && n % 2 == 0 && n <= int.MaxValue / 2)
        .Distinct().OrderBy(n => n).ToArray();

    public static int Pay(int bet, int side, int total) =>
        total == 7 ? bet / 2 : (total < 7 ? 1 : 2) == side ? 2 * bet : 0;

    public long Free(long now) => Purse - Rounds.Values
        .Where(r => !r.Settled && r.Expires > now).Sum(r => (long)r.Bet);

    public void StartDay(int day, int daily, long now)
    {
        if (day <= Day) return;
        Day = day;
        Purse = Math.Max(0, daily);
        // A smaller daily limit cannot cover yesterday's holds. Keep the IDs for recovery.
        if (Free(now) < 0)
            foreach (DiceRound round in Rounds.Values) round.Expires = 0;
    }

    public DiceRound? Ask(long player, string receipt, int bet, int side, int[] bets, long now)
    {
        if (side is not (1 or 2) || !bets.Contains(bet) || Free(now) < bet) return null;
        if (receipt.StartsWith("paid:", StringComparison.Ordinal) ||
            Rounds.TryGetValue(player, out DiceRound? old) && !old.Settled && old.Expires > now) return null;

        DiceRound round = new() { Bet = bet, Side = side, Expires = now + 30 };
        Rounds[player] = round;
        return round;
    }

    public DiceRound? Paid(long player, string id, long now, Func<int> die)
    {
        if (!Rounds.TryGetValue(player, out DiceRound? round) || round.Id != id) return null;
        if (round.Settled) return round;

        if (round.Expires <= now && Free(now) < round.Bet)
            round.Payout = round.Bet;
        else
        {
            round.First = die();
            round.Second = die();
            round.Payout = Pay(round.Bet, round.Side, round.First + round.Second);
        }
        Purse += round.Bet - round.Payout;
        round.Settled = true;
        return round;
    }

    public static string Payment(DiceRound round) => $"paid:{round.Id}:{round.Bet}";

    public DiceRound? Recover(long player, string marker, long now, Func<int> die)
    {
        string[] fields = marker.Split(':');
        if (fields.Length != 3 || fields[0] != "paid" || !Guid.TryParseExact(fields[1], "N", out _) ||
            !int.TryParse(fields[2], out int bet) || bet <= 0 || bet % 2 != 0 || bet > int.MaxValue / 2) return null;
        DiceRound? known = Paid(player, fields[1], now, die);
        // Only a successful ledger read can produce a refund. Never charge the purse.
        return known ?? new DiceRound { Id = fields[1], Bet = bet, Payout = bet, Settled = true };
    }

    public static bool CanCollect(string marker, DiceRound result, bool dead, bool visible, float remaining) =>
        result.Settled && marker == Payment(result) && !dead && (!visible || remaining <= 0);

    // Mark first because inventory callbacks can throw after the mutation.
    // Roll back only when we know that nothing moved.
    public static void Transfer(Dictionary<string, string> data, string key, string marker,
        Func<int> coins, Action transfer, Func<bool> externalChange)
    {
        data.TryGetValue(key, out string? previous);
        int before = coins();
        data[key] = marker;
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

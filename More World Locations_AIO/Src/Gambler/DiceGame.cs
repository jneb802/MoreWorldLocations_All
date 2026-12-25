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
        if (Day == day) return;
        Day = day;
        Purse = Math.Max(0, daily);
        // A smaller daily limit cannot cover yesterday's holds. Keep the IDs for recovery.
        if (Free(now) < 0)
            foreach (DiceRound round in Rounds.Values) round.Expires = 0;
    }

    public DiceRound? Ask(long player, string receipt, int bet, int side, int[] bets, long now)
    {
        if (side is not (1 or 2) || !bets.Contains(bet) || Free(now) < bet) return null;
        if (Rounds.TryGetValue(player, out DiceRound? old) &&
            (old.Settled ? old.Id != receipt : old.Expires > now)) return null;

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

    public static bool CanCollect(string marker, DiceRound result, bool dead, bool visible, float remaining) =>
        result.Settled && marker == "paid:" + result.Id && !dead && (!visible || remaining <= 0);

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

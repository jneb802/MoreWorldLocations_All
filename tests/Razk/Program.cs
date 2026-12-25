using More_World_Locations_AIO;
using Newtonsoft.Json;

static void Check(bool ok, string test)
{
    if (!ok) throw new Exception(test);
    Console.WriteLine("PASS " + test);
}

int[] bets = DiceGame.Bets("10, 20,50,100,100,-4,3,0,junk,2147483646");
Check(bets.SequenceEqual(new[] { 10, 20, 50, 100 }), "valid even bets only");
foreach (int bet in bets)
foreach (int side in new[] { 1, 2 })
{
    int sum = 0;
    for (int a = 1; a <= 6; a++)
    for (int b = 1; b <= 6; b++)
    {
        int payout = DiceGame.Pay(bet, side, a + b);
        bool right = side == 1 ? a + b <= 6 : a + b >= 8;
        if (payout != (right ? bet * 2 : a + b == 7 ? bet / 2 : 0))
            throw new Exception($"Bad payout for {a}, {b}");
        sum += payout;
    }
    Check(sum == 33 * bet, $"33/36 for side {side}, bet {bet}");
}

const long now = 12345;
DiceGame game = new();
game.StartDay(1, 500, now);
DiceRound? Ask(long player, long time = now, string receipt = "") =>
    game.Ask(player, receipt, 100, 1, bets, time);
static int NoRoll() => throw new Exception("Unexpected roll");

Check(game.Ask(1, "", 11, 1, bets, now) == null && game.Ask(1, "", 10, 3, bets, now) == null, "reject invalid bet and side");
DiceRound[] holds = Enumerable.Range(1, 5).Select(i => Ask(i)!).ToArray();
Check(game.Free(now) == 0 && Ask(6) == null, "five shared reservations, sixth refused");
Check(game.Paid(1, holds[1].Id, now, NoRoll) == null && game.Paid(6, "unknown", now, NoRoll) == null, "foreign and unknown IDs");
Check(Ask(1, now + 29) == null && game.Free(now + 30) == 500, "quit before save frees the hold at 30 seconds");
Check(Ask(1, now + 30) != null && game.Paid(1, holds[0].Id, now + 30, NoRoll) == null, "reject stale ID");
game = JsonConvert.DeserializeObject<DiceGame>(JsonConvert.SerializeObject(game))!;
DiceRound win = game.Paid(2, holds[1].Id, now + 31, () => 1)!;
Check(win.Payout == 200 && game.Purse == 400 && game.Free(now + 31) == 300, "recover after paid save and expiry");
game = JsonConvert.DeserializeObject<DiceGame>(JsonConvert.SerializeObject(game))!;
DiceRound replay = game.Paid(2, win.Id, now + 32, NoRoll)!;
Check(replay.First == 1 && replay.Second == 1 && replay.Payout == 200 && game.Purse == 400, "server stopped after roll");
string paid = DiceGame.Payment(win);
Check(Ask(2, now + 32, paid) == null && Ask(2, now + 32, "older") != null, "paid blocks betting but older backup can bet");
DiceRound missing = new DiceGame().Recover(2, paid, now, NoRoll)!;
Check(missing.Id == win.Id && missing.Payout == win.Bet && missing.First == 0 &&
    !DiceGame.CanCollect(missing.Id, missing, false, true, 0), "missing ledger refunds only the saved stake once");
Check(game.Recover(1, "paid:bad:2", now, NoRoll) == null, "malformed payment cannot request refund");

Dictionary<string, string> data = new() { ["world"] = paid };
int balance = 0;
void Fault(bool after)
{
    if (!DiceGame.CanCollect(data["world"], win, false, true, 0)) return;
    try
    {
        DiceGame.Transfer(data, "world", win.Id, () => balance, () =>
        {
            if (after) balance += win.Payout;
            throw new InvalidOperationException();
        }, () => false);
    }
    catch (InvalidOperationException) { }
}
Fault(false);
Check(data["world"] == paid && balance == 0, "failure before insertion leaves payment recoverable");
for (int frame = 0; frame < 3; frame++) Fault(true);
Check(balance == win.Payout && data["world"] == win.Id, "callback after insertion cannot pay again");
try
{
    DiceGame.Transfer(data, "world", paid, () => balance, () =>
    {
        balance -= win.Bet;
        throw new InvalidOperationException();
    }, () => false);
}
catch (InvalidOperationException) { }
Check(data["world"] == paid && balance == win.Bet, "throw after removal retains paid marker");
Check(DiceGame.CanCollect(paid, replay, false, true, 0), "crash before payout save replays result");
Check(!DiceGame.CanCollect(win.Id, replay, false, true, 0), "duplicate payout ignored");
Check(!DiceGame.CanCollect(paid, replay, false, true, 1) && DiceGame.CanCollect(paid, replay, false, false, 1), "close while rolling pays immediately");
Check(!DiceGame.CanCollect(paid, replay, true, false, 0) && DiceGame.CanCollect(paid, replay, false, true, 0), "dead waits for next talk");
int dropped = 0;
DiceGame.Deliver(200, 100, amount => amount - 5, left => dropped += left);
Check(dropped == 190, "only unplaced coins drop");
dropped = 0;
DiceGame.Deliver(200, 999, amount => amount, left => dropped += left);
Check(dropped == 200, "full inventory drops all");

game = new DiceGame();
game.StartDay(1, 100, now);
DiceRound late = Ask(1)!;
Check(Ask(2) == null && Ask(1) == null, "only one player can reserve last bet");
DiceRound other = Ask(2, now + 30)!;
DiceRound refund = game.Paid(1, late.Id, now + 31, NoRoll)!;
Check(refund.Payout == 100 && refund.First == 0 && game.Free(now + 31) == 0, "expired paid round gets full refund");
game.Paid(2, other.Id, now + 32, () => 2);
Check(game.Purse == 0 && Ask(3, now + 32) == null, "empty purse refuses new bets");
game.StartDay(0, 100, now + 32);
game.StartDay(1, 100, now + 32);
Check(game.Purse == 0 && game.Day == 1, "clock rollback and return do not refill purse");
game.StartDay(2, 100, now + 33);
DiceRound loss = Ask(3, now + 33)!;
game.Paid(3, loss.Id, now + 34, () => 6);
Check(game.Purse == 200, "lost bet increases purse");
game.StartDay(3, 100, now + 35);
Check(game.Purse == 100, "daily reset discards surplus");

Random random = new(240);
for (int i = 0; i < 50000; i++)
{
    long time = now + 36 + i;
    game.StartDay(4 + i / 500, random.Next(10, 501), time);
    long player = random.Next(30);
    game.Rounds.TryGetValue(player, out DiceRound? previous);
    if (previous != null && !previous.Settled && random.Next(3) != 0)
        game.Paid(player, previous.Id, time, () => random.Next(1, 7));
    else
        game.Ask(player, previous?.Id ?? "", bets[random.Next(4)], random.Next(1, 3), bets, time);
    if (game.Purse < 0 || game.Free(time) < 0) throw new Exception("Negative purse");
}
Check(true, "50,000 mixed requests across 100 days");

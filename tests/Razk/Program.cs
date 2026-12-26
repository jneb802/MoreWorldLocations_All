using More_World_Locations_AIO;
using Newtonsoft.Json;

static void Check(bool ok, string test)
{
    if (!ok) throw new Exception(test);
    Console.WriteLine("PASS " + test);
}

int[] bets = DiceGame.Bets("10, 20,50,100,100,-4,3,0,junk,2147483646");
Check(bets.SequenceEqual(new[] { 10, 20, 50, 100 }), "valid even bets only");
Dictionary<string, string> character = new() { ["MWL_Razk_42"] = "paid:test" };
Check(DiceGame.FirstVisit(character) && !DiceGame.FirstVisit(new(character)) &&
    character["MWL_Razk_42"] == "paid:test" && DiceGame.FirstVisit(new()), "rules once per character, independent of payment");
Check(DiceGame.LimitBet(bets, -1, 100) == 0 && DiceGame.LimitBet(bets, 4, 100) == 3 &&
    DiceGame.LimitBet(bets, 2, 49) == 1 && DiceGame.LimitBet(bets, 2, 50) == 2 &&
    DiceGame.LimitBet(bets, 1, 0) == 0 && DiceGame.LimitBet(Array.Empty<int>(), 1, 100) == 0,
    "bet steps stop at the first and last affordable bets, including empty lists");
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
DiceRound? Ask(long player, long time = now, string receipt = "") =>
    game.Ask(player, receipt, 100, 1, bets, time);
static int NoRoll() => throw new Exception("Unexpected roll");

Check(game.Ask(1, "", 11, 1, bets, now) == null && game.Ask(1, "", 10, 3, bets, now) == null, "reject invalid bet and side");
DiceRound first = Ask(1)!;
DiceRound second = Ask(2)!;
Check(game.Paid(1, second.Id, NoRoll) == null && game.Paid(6, "unknown", NoRoll) == null, "foreign and unknown IDs");
Check(Ask(1, now + 29) == null && Ask(1, now + 30) != null, "unpaid request expires after 30 seconds");
Check(game.Paid(1, first.Id, NoRoll) == null, "reject stale ID");
game = JsonConvert.DeserializeObject<DiceGame>(JsonConvert.SerializeObject(game))!;
DiceRound win = game.Recover(2, DiceGame.Payment(second), () => 1)!;
Check(win.Payout == 200, "recover after paid save");
game = JsonConvert.DeserializeObject<DiceGame>(JsonConvert.SerializeObject(game))!;
DiceRound replay = game.Paid(2, win.Id, NoRoll)!;
Check(replay.First == 1 && replay.Second == 1 && replay.Payout == 200, "server stopped after roll");
string paid = DiceGame.Payment(win);
Check(Ask(2, now + 32, paid) == null && Ask(2, now + 32, "older") != null, "paid blocks betting but older backup can bet");
DiceRound missing = new DiceGame().Recover(2, paid, NoRoll)!;
Check(missing.Id == win.Id && missing.Payout == win.Bet && missing.First == 0 &&
    !DiceGame.CanCollect(missing.Id, missing, false, true, 0), "missing ledger refunds only the saved stake once");
Check(game.Recover(1, "paid:bad:2", NoRoll) == null, "malformed payment cannot request refund");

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

int[] large = DiceGame.Bets("1073741822,1073741824");
Check(large.SequenceEqual(new[] { 1073741822 }) && DiceGame.Pay(large[0], 1, 2) == 2147483644,
    "largest safe even bet doubles without overflow");

game = new DiceGame();
int received = 0;
for (int i = 1; i <= 10000; i++)
{
    DiceRound request = Ask(1) ?? throw new Exception($"Win {i} refused");
    DiceRound result = game.Recover(1, DiceGame.Payment(request), () => 1)!;
    DiceGame.Deliver(result.Payout, 999, amount => { received += amount; return 0; },
        _ => throw new Exception("Unexpected drop"));
    if (received != i * 200) throw new Exception($"Incorrect payment for win {i}");
}
Check(received == 2000000, "10,000 consecutive wins pay exactly 200 coins each");

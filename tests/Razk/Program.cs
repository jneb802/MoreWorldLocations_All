using More_World_Locations_AIO;

static void Check(bool ok, string test)
{
    if (!ok) throw new Exception(test);
    Console.WriteLine("PASS " + test);
}

const int max = 1073741822;
int[] bets = { 2, 6, 42, 158, 12002, max };
Dictionary<string, string> character = new() { ["MWL_Razk_42"] = "paid:test" };
Check(DiceGame.FirstVisit(character) && !DiceGame.FirstVisit(new(character)) &&
    character["MWL_Razk_42"] == "paid:test" && DiceGame.FirstVisit(new()), "rules once per character, independent of payment");
Check(DiceGame.Limit(int.MaxValue) == max && DiceGame.Limit(501) == 500 && DiceGame.Limit(1) == 0,
    "all in rounds down to the largest affordable safe even bet");
static void CheckSteps(int bet, int coins, int? minus100, int? minus10, int? plus10, int? plus100)
{
    Check(DiceGame.Step(bet, -100, coins) == minus100 && DiceGame.Step(bet, -10, coins) == minus10 &&
          DiceGame.Step(bet, 10, coins) == plus10 && DiceGame.Step(bet, 100, coins) == plus100,
          $"exact steps at {bet} with {coins} coins");
}
CheckSteps(2, 200, null, null, 12, 102);
CheckSteps(10, 200, null, null, 20, 110);
CheckSteps(20, 200, null, 10, 30, 120);
CheckSteps(100, 201, null, 90, 110, 200);
CheckSteps(102, 201, 2, 92, 112, null);
CheckSteps(200, 201, 100, 190, null, null);
CheckSteps(12, 13, null, 2, null, null);
CheckSteps(2, 11, null, null, null, null);
CheckSteps(0, 1, null, null, null, null);
CheckSteps(21, 121, null, 11, 31, null);
CheckSteps(max, int.MaxValue, max - 100, max - 10, null, null);
CheckSteps(int.MaxValue, int.MaxValue, null, null, null, null);
Check(!DiceGame.Valid(21, 121), "odd typed bet cannot start a roll");
foreach (int bet in bets)
foreach (int side in new[] { 1, 2 })
{
    long sum = 0;
    for (int a = 1; a <= 6; a++)
    for (int b = 1; b <= 6; b++)
    {
        int payout = DiceGame.Pay(bet, side, a + b);
        bool right = side == 1 ? a + b <= 6 : a + b >= 8;
        if (payout != (right ? bet * 2 : a + b == 7 ? bet / 2 : 0))
            throw new Exception($"Bad payout for {a}, {b}");
        sum += payout;
    }
    Check(sum == 33L * bet, $"33/36 for side {side}, bet {bet}");
}

DiceGame game = new();
static string Id() => Guid.NewGuid().ToString("N");
static int NoRoll() => throw new Exception("Unexpected roll");
foreach (int invalid in new[] { -2, 0, 1, 3, max+1, max+2, int.MaxValue })
    Check(game.Roll(1, Id(), invalid, 1, int.MaxValue, NoRoll) == null, $"server refuses {invalid}");
Check(game.Roll(1, Id(), 42, 1, 41, NoRoll) == null && game.Roll(1, Id(), 2, 3, 10, NoRoll) == null,
    "server refuses overdraw and unknown side");
Check(!DiceGame.CanStart(20, 100, true, 1, 2) && !DiceGame.CanStart(20, 100, false, 1, 1) &&
    DiceGame.CanStart(20, 100, false, 1, 2), "double click blocked while waiting and in same frame only");
string id = Id();
string paid = DiceGame.Payment(id, 42);
DiceRound win = game.Roll(1, id, 42, 1, 43, () => 1)!;
DiceRound loss = game.Roll(2, Id(), max, 2, max, () => 2)!;
Check(win.Payout == 84 && loss.Payout == 0 && game.Roll(1, id, 42, 1, 43, NoRoll) == win,
    "two players and duplicate request");
Check(DiceGame.Pending(paid, out string request, out int stake) && game.Recover(1, request, stake) == win &&
    game.Recover(2, loss.Id, max) == loss, "disconnect after roll replays each result");
Check(new DiceGame().Recover(1, id, 42)?.Payout == 42 && game.Recover(2, id, 42)?.First == 0,
    "lost request refunds only the stake without using another player's result");
Check(!DiceGame.Pending("paid:bad:2", out _, out _) && !DiceGame.Pending("paid", out _, out _),
    "malformed receipt rejected");
Dictionary<string, string> data = new() { ["world"] = paid };
int balance = 0;
void Fault(bool after)
{
    if (!DiceGame.CanCollect(data.GetValueOrDefault("world", ""), win, false)) return;
    try
    {
        DiceGame.Transfer(data, "world", "", () => balance, () =>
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
Check(balance == win.Payout && !data.ContainsKey("world"), "callback after insertion cannot pay again");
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
Check(!DiceGame.CanCollect("", win, false) && !DiceGame.CanCollect(paid, win, true) &&
    DiceGame.CanCollect(paid, win, false), "collect only a matching pending payment while alive");
int dropped = 0;
DiceGame.Deliver(200, 100, amount => amount - 5, left => dropped += left);
Check(dropped == 190, "only unplaced coins drop");
dropped = 0;
DiceGame.Deliver(200, 999, amount => amount, left => dropped += left);
Check(dropped == 200, "full inventory drops all");

Check(game.Roll(1, Id(), max, 1, max, () => 1)?.Payout == 2147483644,
    "largest safe even bet doubles without overflow");

game = new DiceGame();
int received = 0;
for (int i = 1; i <= 10000; i++)
{
    DiceRound result = game.Roll(1, Id(), 100, 1, 100, () => 1)!;
    DiceGame.Deliver(result.Payout, 999, amount => { received += amount; return 0; },
        _ => throw new Exception("Unexpected drop"));
    if (received != i * 200) throw new Exception($"Incorrect payment for win {i}");
}
Check(received == 2000000, "10,000 consecutive wins pay exactly 200 coins each");

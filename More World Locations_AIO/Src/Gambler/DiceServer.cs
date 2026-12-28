using HarmonyLib;
using Newtonsoft.Json;

namespace More_World_Locations_AIO;

[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
internal static class DiceServer
{
    internal const string Request = "MWL_RazkRoll";
    private const string Reply = "MWL_RazkReply";

    private static DiceGame game = null!;

    private static void Postfix()
    {
        game = new DiceGame();
        ZRoutedRpc.instance.Register<string, int, int, int>(Request, Receive);
        ZRoutedRpc.instance.Register<string, string>(Reply, Answer);
    }

    private static void Answer(long sender, string token, string json)
    {
        if (sender != ZRoutedRpc.instance.GetServerPeerID()) return;
        DiceWindow.Answer(token, JsonConvert.DeserializeObject<DiceRound>(json));
    }

    private static void Receive(long sender, string token, int bet, int side, int coins)
    {
        if (!ZNet.instance.IsServer() || sender == 0 || token.Length != 32) return;
        long player = sender == ZNet.GetUID() && Player.m_localPlayer
            ? Player.m_localPlayer.GetPlayerID() : ShipmentManager.GetSenderPlayerID(sender);
        if (player == 0) return;

        // Remote inventories live on the client. Validate the pre-payment count sent with the stake.
        DiceRound? result = side == 0 ? game.Recover(player, token, bet) :
            Gambler.Enabled ? game.Roll(player, token, bet, side, coins, () => UnityEngine.Random.Range(1, 7)) : null;
        ZRoutedRpc.instance.InvokeRoutedRPC(sender, Reply, token, JsonConvert.SerializeObject(result));
    }
}

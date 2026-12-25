using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
internal static class DiceServer
{
    internal const string Request = "MWL_RazkRequest";
    private const string Reply = "MWL_RazkReply";

    private static void Postfix()
    {
        ZRoutedRpc.instance.Register<string, string, int, int>(Request, Receive);
        ZRoutedRpc.instance.Register<string, long, string>(Reply, Answer);
    }

    private static void Answer(long sender, string token, long free, string json)
    {
        if (sender != ZRoutedRpc.instance.GetServerPeerID()) return;
        DiceWindow.Answer(token, free, JsonConvert.DeserializeObject<DiceRound>(json));
    }

    // A zero bet reads the balance or recovers a payment.
    private static void Receive(long sender, string token, string marker, int bet, int side)
    {
        if (!ZNet.instance.IsServer() || sender == 0 || token.Length != 32 || marker.Length > 48) return;
        long player = sender == ZNet.GetUID() && Player.m_localPlayer
            ? Player.m_localPlayer.GetPlayerID() : ShipmentManager.GetSenderPlayerID(sender);
        if (player == 0) return;

        long free = -1;
        DiceRound? result = null;
        try
        {
            string path = Path.Combine(Paths.ConfigPath, $"MWL_Razk_{ZNet.instance.GetWorldUID()}.json");
            DiceGame game;
            try { game = JsonConvert.DeserializeObject<DiceGame>(File.ReadAllText(path)) ?? throw new InvalidDataException(path); }
            catch (FileNotFoundException) { game = new DiceGame(); }
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int day = EnvMan.instance.GetDay();
            bool changed = day > game.Day;
            game.StartDay(day, BepinexConfigs.DailyPurse.Value, now);
            if (bet == 0 && marker.StartsWith("paid:", StringComparison.Ordinal))
                result = game.Recover(player, marker, now, () => UnityEngine.Random.Range(1, 7));
            else if (bet > 0 && Gambler.Enabled)
                result = game.Ask(player, marker, bet, side, DiceGame.Bets(BepinexConfigs.Bets.Value), now);

            if (changed || result != null)
            {
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonConvert.SerializeObject(game));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            free = game.Free(now);
        }
        catch (Exception error)
        {
            Debug.LogError($"MWL Razk could not process round: {error}");
            result = null;
        }
        ZRoutedRpc.instance.InvokeRoutedRPC(sender, Reply, token, free, JsonConvert.SerializeObject(result));
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class BridgeServer
{
    private const string Request = "MWL_BridgeRequest", Reply = "MWL_BridgeReply", Payment = "MWL_BridgeCoins";
    private static BridgeJobs source = null!;
    private static BridgeLedger? ledger;
    private static string path = "";
    private static readonly Dictionary<(long, string), float> next = new();
    internal static event Action<string, List<BridgeJob>, BridgeTest>? Received;

    [HarmonyPostfix, HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
    private static void Start()
    {
        ledger = null;
        next.Clear();
        if (ZNet.instance.IsServer())
        {
            source = new BridgeJobs();
            path = Path.Combine(BepInEx.Paths.ConfigPath, $"MWL-bridges-{ZNet.instance.GetWorldUID()}.json");
        }
        ZRoutedRpc.instance.Register<string, string>(Request, Handle);
        ZRoutedRpc.instance.Register<string, ZPackage>(Reply, Answer);
        ZRoutedRpc.instance.Register<string, int>(Payment, Collect);
    }

    internal static void Send(string action, string id = "") => ZRoutedRpc.instance.InvokeRoutedRPC(Request, action, id);

    private static long PlayerId(long sender) => sender == ZNet.GetUID() && Player.m_localPlayer
        ? Player.m_localPlayer.GetPlayerID() : ShipmentManager.GetSenderPlayerID(sender);

    private static bool Near(long sender, BridgeJob job)
    {
        Vector3? pos = sender == ZNet.GetUID() && Player.m_localPlayer ? Player.m_localPlayer.transform.position :
            ZDOMan.instance.GetZDO(ZNet.instance.GetPeer(sender).m_characterID)?.GetPosition();
        return pos.HasValue && global::Utils.DistanceXZ(pos.Value, job.Sign) <= 6 && Mathf.Abs(pos.Value.y - job.From.y) <= 10;
    }

    private static void Handle(long sender, string action, string id)
    {
        if (!ZNet.instance.IsServer() || sender == 0 || id.Length > 512 ||
            action is not ("browse" or "take" or "leave" or "test" or "receipt" or "sync")) return;
        long player = PlayerId(sender);
        if (player == 0) return;
        try
        {
            ledger ??= BridgeLedger.Load(path);
            if (action == "receipt")
            {
                if (ledger.Due.TryGetValue(id, out Dictionary<long, int> due) && due.ContainsKey(player))
                {
                    ledger.Receipt(id, player);
                    ledger.Save(path);
                }
                return;
            }
            // A browse request must never suppress the following confirmation.
            if (next.TryGetValue((sender, action), out float until) && Time.unscaledTime < until) return;
            next[(sender, action)] = Time.unscaledTime + .2f;
            bool ready = source.Ready;
            List<BridgeJob> jobs = ready && (action != "sync" || ledger.Active.ContainsKey(player)) ? source.List().ToList() : new();
            BridgeTest result = new();
            if (ready && ledger.Active.TryGetValue(player, out string current) && !jobs.Any(j => j.Id == current))
            {
                ledger.Clear(current);
                ledger.Save(path);
            }
            if (action is "take" or "leave" or "test")
            {
                BridgeJob? job = jobs.Find(j => j.Id == id);
                result.Message = "This job is no longer available.";
                if (job != null && action == "take" && !ledger.Active.ContainsKey(player) && source.Take(id))
                {
                    ledger.Active[player] = id;
                    ledger.Save(path);
                    result.Message = "Follow the bridge mark.\nPut away your hammer and use the bank sign to test.";
                }
                else if (job != null && ledger.Assigned(player, id))
                {
                    if (action == "leave" && (ledger.Active.Values.Count(j => j == id) > 1 || source.Leave(id)))
                    {
                        ledger.Active.Remove(player);
                        ledger.Save(path);
                        result.Message = "You gave up the job.";
                    }
                    if (action == "test" && Near(sender, job))
                    {
                        List<ZDO> pieces = BridgeJobs.Pieces(job);
                        result = source.Test(job, pieces);
                        if (result.Passed)
                        {
                            if (pieces.Count == 0 || !source.Complete(id, player))
                                result = new BridgeTest { Message = "Could not confirm this bridge. Try again." };
                            else
                            {
                                ledger.Complete(id, job.Pay, pieces.Select(p => p.GetLong(ZDOVars.s_creator)).ToList());
                                ledger.Save(path);
                                jobs.Remove(job);
                                result.Message = ledger.Paid[id].Contains(player) ? "You already received pay for this bridge." :
                                    ledger.Due[id].ContainsKey(player) ? "" : "You built too little of this bridge.";
                                foreach (ZNetPeer peer in ZNet.instance.GetPeers().ToArray())
                                    if (peer.m_uid != sender && peer.IsReady()) Notify(peer.m_uid, "sync", jobs, result);
                                if (Player.m_localPlayer && sender != ZNet.GetUID()) Notify(ZNet.GetUID(), "sync", jobs, result);
                            }
                        }
                    }
                }
            }
            Notify(sender, action, jobs, result);
        }
        catch (Exception error)
        {
            Debug.LogError($"MWL bridge jobs: {error}");
            ledger = null;
            ReplyTo(sender, action, new(), new BridgeTest { Message = "Bridge jobs are unavailable." });
        }
    }

    private static void Notify(long sender, string action, List<BridgeJob> jobs, BridgeTest result)
    {
        long player = PlayerId(sender);
        if (player == 0) return;
        foreach (BridgeJob job in jobs) job.Mine = ledger!.Assigned(player, job.Id);
        ReplyTo(sender, action, jobs.Where(j => action == "browse" || j.Mine).ToList(), result);
        foreach (KeyValuePair<string, Dictionary<long, int>> entry in ledger!.Due.ToList())
            if (entry.Value.TryGetValue(player, out int amount))
                ZRoutedRpc.instance.InvokeRoutedRPC(sender, Payment, entry.Key, amount);
    }

    private static void ReplyTo(long sender, string action, List<BridgeJob> jobs, BridgeTest result)
    {
        ZPackage data = new();
        data.Write(result.Passed);
        data.Write(result.Message);
        data.Write(result.FailedRules);
        data.Write(result.Missing.Length);
        foreach (Vector3 point in result.Missing) data.Write(point);
        data.Write(jobs.Count);
        foreach (BridgeJob job in jobs)
        {
            data.Write(job.Id);
            data.Write(job.From);
            data.Write(job.To);
            data.Write(job.Span);
            data.Write(job.Mine);
        }
        ZRoutedRpc.instance.InvokeRoutedRPC(sender, Reply, action, data);
    }

    private static void Answer(long sender, string action, ZPackage data)
    {
        if (sender != ZRoutedRpc.instance.GetServerPeerID() || !Player.m_localPlayer) return;
        BridgeTest result = new() { Passed = data.ReadBool(), Message = data.ReadString(), FailedRules = data.ReadInt(), Missing = new Vector3[data.ReadInt()] };
        for (int i = 0; i < result.Missing.Length; ++i) result.Missing[i] = data.ReadVector3();
        List<BridgeJob> jobs = new();
        for (int n = data.ReadInt(); n > 0; --n)
            jobs.Add(new BridgeJob { Id = data.ReadString(), From = data.ReadVector3(), To = data.ReadVector3(),
                Span = data.ReadSingle(), Mine = data.ReadBool() });
        Received?.Invoke(action, jobs, result);
    }

    private static void Collect(long sender, string id, int amount)
    {
        Player player = Player.m_localPlayer;
        if (sender != ZRoutedRpc.instance.GetServerPeerID() || !player || player.IsDead() || !StoreGui.instance) return;
        string key = $"MWL_Bridge_{ZNet.instance.GetWorldUID()}_{id}";
        if (!(player.m_customData.TryGetValue(key, out string receipt) && receipt == "paid"))
        {
            ItemDrop coin = StoreGui.instance.m_coinPrefab;
            Inventory bag = player.GetInventory();
            ItemDrop.ItemData stack = coin.m_itemData.Clone();
            stack.m_dropPrefab = coin.gameObject;
            stack.m_worldLevel = Game.m_worldLevel;
            bool dropped = false;
            DiceGame.Transfer(player.m_customData, key, "paid", () => bag.CountItems(stack.m_shared.m_name),
                () => DiceGame.Deliver(amount, stack.m_shared.m_maxStackSize, count =>
                {
                    ItemDrop.ItemData item = stack.Clone();
                    item.m_stack = count;
                    return bag.AddItem(item) ? 0 : item.m_stack;
                }, left =>
                {
                    dropped = true;
                    ItemDrop.DropItem(stack, left, player.transform.position + Vector3.up * .5f, Quaternion.identity);
                }), () => dropped);
            BridgePanel.Passed(amount);
        }
        Send("receipt", id);
    }

#if DEBUG
    internal static void Practice(Vector3 position)
    {
        source = new PracticeBridges(position);
        path = Path.Combine(BepInEx.Paths.ConfigPath, $"MWL-practice-{ZNet.instance.GetWorldUID()}.json");
        ledger = null;
    }
#endif
}

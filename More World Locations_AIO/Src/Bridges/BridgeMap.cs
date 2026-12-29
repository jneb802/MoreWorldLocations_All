using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class BridgeMap
{
    private static Vector3 builder;
    private static Minimap.PinData? pin;
    private static Sprite? icon;
    internal static Sprite Icon => icon ? icon! : icon = DrawBridge();
    internal const string Rules = "No gaps. Build a 2 m wide floor at least 0.3 m above water. Leave 2.2 m clear above it.";
    internal static BridgeJob? Active { get; private set; }

    private static Sprite DrawBridge()
    {
        Texture2D texture = new(40, 40, TextureFormat.RGBA32, false);
        for (int y = 0; y < 40; y++)
        for (int x = 0; x < 40; x++)
        {
            int side = Mathf.Abs(x - 20);
            int arch = 23 - side * side / 24;
            bool post = side >= 14 && side <= 17 && y >= 7 && y <= 26;
            bool deck = side < 15 && (y >= arch - 4 && y <= arch || y == arch + 4 || side % 6 == 0 && y > arch && y < arch + 4);
            texture.SetPixel(x, y, post || deck ? Color.white : side <= 18 && y >= arch - 6 && y <= arch + 5 ? Color.black : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 40, 40), new Vector2(.5f, .5f));
    }

    internal static string Row(BridgeJob job, float distance) =>
        $"{job.Span:0} m<pos=85>{distance:0} m<pos=185><color=yellow>{job.Pay}</color>";

    internal static string Detail(BridgeJob job) =>
        $"{job.Span:0} m • {job.Pay} coins • {(job.Mine ? "Give up job" : "Take job")}\n{Rules}\nPlace at least one fifth of the pieces for pay.";

    [HarmonyPostfix, HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
    private static void Setup()
    {
        pin = null;
        Active = null;
        BridgeServer.Received -= Receive;
        BridgeServer.Received += Receive;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
    private static void Restore(Player __instance)
    {
        if (__instance == Player.m_localPlayer) __instance.StartCoroutine(RestoreAfterJoin(__instance));
    }

    private static System.Collections.IEnumerator RestoreAfterJoin(Player player)
    {
        yield return new WaitForSeconds(2);
        if (player && player == Player.m_localPlayer && ZRoutedRpc.instance != null) BridgeServer.Send("sync");
    }

    private static bool Discovered(Minimap map, BridgeJob job)
    {
        int steps = Mathf.CeilToInt(job.Span / 2);
        for (int i = 0; i <= steps; ++i)
            if (!map.IsExplored(Vector3.Lerp(job.From, job.To, (float)i / steps))) return false;
        return true;
    }

    internal static void Browse(Vector3 position)
    {
        builder = position;
        BridgeServer.Send("browse");
    }

    private static void Receive(string action, List<BridgeJob> jobs, BridgeTest result)
    {
        Minimap map = Minimap.instance;
        if (!map) return;
        if (pin != null) map.RemovePin(pin);
        pin = null;
        Active = jobs.Find(j => j.Mine);
        if (Active != null && Discovered(map, Active))
        {
            pin = map.AddPin(Active.Center, Minimap.PinType.Icon4, "Your job", false, false);
            pin.m_icon = Icon;
            pin.m_doubleSize = true;
        }
        Player player = Player.m_localPlayer;
        if (action == "browse")
        {
            List<BridgeJob> visible = jobs.Where(j => (Active == null || j.Mine) && Discovered(map, j)).OrderBy(j => global::Utils.DistanceXZ(j.Center, builder)).ToList();
            if (visible.Count > 0 && PortMap.Available) PortMap.OpenJobs(builder, visible);
            else player.Message(MessageHud.MessageType.Center, jobs.Count == 0 ? "I have no bridge work." :
                !PortMap.Available ? "The map is disabled." : "Explore the river banks to find work.");
        }
        else if (action != "sync" && result.Message.Length > 0)
            player.Message(MessageHud.MessageType.Center, result.Message);
    }
}

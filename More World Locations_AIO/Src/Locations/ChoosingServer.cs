using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class ChoosingServer
{
    internal const string Home = "mwl258_home", Shot = "MWL258_Spit", Impact = "MWL258_Impact";
    internal const string State = "mwl258_state", Release = "mwl258_release";
    internal const string Victory = "MWL258_Victory";
    internal static readonly Vector3 Offset = new(-24.812f, 9.353f, 14.386f);
    internal static readonly int Bird = "FallenValkyrie".GetStableHashCode();
    internal static readonly int Anchor = "MWL_258_cliff_ashlands5".GetStableHashCode();
    internal static readonly int Grave = "MWL_258_GraveStone_CharredTwitcherNest".GetStableHashCode();
    internal const string ProjectileName = "fallenvalkyrie_spit_projectile";
    private static readonly Dictionary<ZDOID, ZDOID> Birds = new();
    private static readonly Dictionary<ZDOID, ChoosingDeath<Vector3>> Deaths = new();
    private static ChoosingShots<ZDOID> flights = new();
    private static readonly HashSet<Vector2s> Active = new();

    [HarmonyPrefix, HarmonyPatch(typeof(ZNet), "Awake")]
    private static void Reset()
    {
        Active.Clear();
        Birds.Clear();
        Deaths.Clear();
        flights = new();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(ZNet), "Awake")]
    private static void Register(ZNet __instance)
    {
        if (!__instance.IsServer()) return;
        ZRoutedRpc.instance.Register<ZDOID, ZDOID>(Shot, Launch);
        ZRoutedRpc.instance.Register<ZDOID, ZDOID, Vector3>(Impact, Hit);
        ZRoutedRpc.instance.Register<ZDOID, Vector3>(Victory, Win);
    }

    // A dedicated server has world records but no loaded scene at the ridge.
    internal static ZDO? Find(Vector3 p, int hash, float range)
    {
        List<ZDO> sector = ZDOMan.instance.m_objectsBySector[ZoneSystem.GetSectorIndex(p).Sector];
        if (sector != null)
            foreach (ZDO obj in sector)
                if (obj.GetPrefab() == hash && global::Utils.DistanceXZ(obj.GetPosition(), p) < range)
                    return obj;
        return null;
    }

    internal static ZDO? Perch(Vector3 center) => Find(center + Offset, Anchor, 1);
    internal static int Index(Vector3 delta) => delta.x > 0 ? 2 : delta.z > 0 ? 1 : 0;
    internal static ChoosingState Read(ZDO rock) => new(rock.GetInt(State));

    internal static void Track(ZoneSystem zones, Vector3 site)
    {
        if (ZNet.instance.IsServer() && Active.Add(ZoneSystem.GetZone(site)))
            zones.StartCoroutine(Watch(site));
    }

    // Only the server writes these keys. The inert anchor needs no simulation
    // ownership. Leave vanilla ownership distribution alone.
    private static System.Collections.IEnumerator Watch(Vector3 site)
    {
        WaitForSeconds interval = new(.5f);
        ZDO? rock = null;
        while (true)
        {
            yield return interval;
            if (rock == null || !rock.IsValid() || rock.GetPrefab() != Anchor)
                rock = Perch(site);
            if (rock == null) continue;
            ChoosingState state = Read(rock);
            if (state.Defeated) yield break;
            Vector3 center = rock.GetPosition() - Offset;
            bool summit = false, near = false, approach = false;
            foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList())
            {
                ZDO player = ZDOMan.instance.GetZDO(info.m_characterID);
                if (player == null) continue;
                Vector3 p = player.GetPosition();
                float r = global::Utils.DistanceXZ(center, p);
                if (player.GetFloat(ZDOVars.s_health, 1) <= 0 || Mathf.Abs(p.y-center.y) > ChoosingState.Boundary) continue;
                near |= r <= ChoosingState.Boundary;
                approach |= r <= ChoosingState.Approach;
                summit |= r <= ChoosingState.Summit && Mathf.Abs(p.y-center.y-ChoosingState.Height) < ChoosingState.SummitTolerance;
            }
            if (!approach && !state.Awake) continue;
            long left = rock.GetLong("mwl258_left");
            if (left != 0 && (near || !state.Awake)) rock.Set("mwl258_left", left = 0L);
            else if (!near && state.Awake && left == 0)
                rock.Set("mwl258_left", left = ZNet.instance.GetTime().Ticks);
            double absent = left == 0 ? 0 : (ZNet.instance.GetTime().Ticks-left) / 1e7;
            ChoosingState updated = state.Visit(summit, absent);
            if (updated.Bits != state.Bits) rock.Set(State, updated.Bits);
            if (approach && (!Birds.TryGetValue(rock.m_uid, out ZDOID id) || ZDOMan.instance.GetZDO(id) == null))
                Bind(rock, center);
            if (updated.Awake && Birds.TryGetValue(rock.m_uid, out ZDOID current) &&
                ZDOMan.instance.GetZDO(current) is ZDO bird && bird.HasOwner())
                Death(current).Observe(bird.GetOwner());
        }
    }

    private static void Bind(ZDO rock, Vector3 center)
    {
        // IDs can change on load. Match the saved home before creating anything.
        for (int x = -1; x <= 1; ++x)
        for (int z = -1; z <= 1; ++z)
        {
            Vector3 point = center + new Vector3(x*64, 0, z*64);
            List<ZDO> sector = ZDOMan.instance.m_objectsBySector[ZoneSystem.GetSectorIndex(point).Sector];
            if (sector == null) continue;
            foreach (ZDO obj in sector)
                if (obj.GetPrefab() == Bird && obj.GetVec3(Home, out Vector3 home) && (home-center).sqrMagnitude < 1)
                {
                    Birds[rock.m_uid] = obj.m_uid;
                    return;
                }
        }
        ZDO bird = ZDOMan.instance.CreateNewZDO(ChoosingFight.Rest(center), Bird);
        bird.Persistent = true;
        bird.Type = ZDO.ObjectType.Prioritized;
        bird.SetPrefab(Bird);
        bird.SetRotation(Quaternion.LookRotation(center - bird.GetPosition()));
        bird.Set(Home, center);
        bird.Set(ZDOVars.s_sleeping, true);
        Birds[rock.m_uid] = bird.m_uid;
    }

    private static ChoosingDeath<Vector3> Death(ZDOID uid)
    {
        if (!Deaths.TryGetValue(uid, out ChoosingDeath<Vector3> death))
            Deaths.Add(uid, death = new());
        return death;
    }

    // OnDeath runs on the simulator before the normal drop and DestroyZDO.
    // World unloading and administrative removal are not victories.
    private static void Win(long sender, ZDOID uid, Vector3 position)
    {
        ZDO bird = ZDOMan.instance.GetZDO(uid);
        if (bird == null || bird.GetPrefab() != Bird ||
            !bird.GetVec3(Home, out Vector3 center)) return;
        ZDO? rock = Perch(center);
        if (rock == null || !Birds.TryGetValue(rock.m_uid, out ZDOID current) || current != uid) return;
        if (Read(rock).Vulnerable) Death(uid).Report(sender, bird.GetOwner(), position);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(ZDOMan), "HandleDestroyedZDO")]
    private static void Removed(ZDOMan __instance, ZDOID uid)
    {
        if (Deaths.Count == 0 || !Deaths.TryGetValue(uid, out ChoosingDeath<Vector3> death)) return;
        Deaths.Remove(uid);
        if (!death.Reported) return;
        ZDO bird = __instance.GetZDO(uid);
        if (bird == null || !bird.GetVec3(Home, out Vector3 center)) return;
        ZDO? rock = Perch(center);
        if (rock == null || !Read(rock).TryReward(out ChoosingState won)) return;
        rock.Set(State, won.Bits);
        Reward(center, death.Position);
    }

    private static void Reward(Vector3 center, Vector3 position)
    {
        Vector3 summit = center + Vector3.up * ChoosingState.Height;
        Vector3 drop = global::Utils.DistanceXZ(position, center) <= ChoosingState.Summit &&
            Mathf.Abs(position.y - summit.y) <= 2 ? position : summit;
        drop += Vector3.up;
        string[] colors = { "Red", "Blue", "Green" };
        for (int i = 0; i < colors.Length; i++)
        {
            GameObject gem = ZNetScene.instance.GetPrefab("Gemstone" + colors[i]);
            GameObject item = Object.Instantiate(gem, drop + Vector3.right * (i - 1), Quaternion.identity);
            if (i == 1) item.GetComponent<ZNetView>().GetZDO().Set("mwl258_iolite", true);
        }
        Vector3[] graves = { new(-7.94f, 0, -4.24f), new(-6.94f, 0, 5.73f), new(8.43f, 0, -3.16f) };
        // A dedicated server unloads its own non-persistent effects outside
        // its active area. Let a player at the ridge simulate all three.
        ZNetPeer? viewer = ZNet.instance.IsDedicated()
            ? ZNet.instance.GetPeers().Find(peer => peer.IsReady() &&
                global::Utils.DistanceXZ(peer.GetRefPos(), center) <= ChoosingState.Approach)
            : null;
        for (int i = 0; i < graves.Length; i++)
        {
            Vector3 spot = center + graves[i];
            Vector3 p = Find(spot, Grave, 1)?.GetPosition() ?? spot + Vector3.up * ChoosingState.Height;
            GameObject rocket = ZNetScene.instance.GetPrefab("vfx_Firework_Rocket_" + colors[i]);
            GameObject effect = Object.Instantiate(rocket, p + Vector3.up * 1.5f, Quaternion.identity);
            if (viewer != null) effect.GetComponent<ZNetView>().GetZDO().SetOwner(viewer.m_uid);
        }
    }

    // The flat Iolite is thinner than the Ashlands ground detail. Give only
    // this drop a little more clearance, also after a change of simulator.
    [HarmonyPostfix, HarmonyPatch(typeof(ItemDrop), "Start")]
    private static void ShowIolite(ItemDrop __instance)
    {
        if (!__instance.m_itemData.m_dropPrefab || __instance.m_itemData.m_dropPrefab.name != "GemstoneBlue") return;
        ZNetView view = __instance.GetComponent<ZNetView>();
        if (!view || !view.IsValid() || !view.GetZDO().GetBool("mwl258_iolite")) return;
        BoxCollider support = __instance.gameObject.AddComponent<BoxCollider>();
        support.size = Vector3.one * .23f;
    }

    private static void Launch(long sender, ZDOID id, ZDOID shot)
    {
        ZDO bird = ZDOMan.instance.GetZDO(id);
        if (bird == null || bird.GetOwner() != sender || shot.UserID != sender ||
            bird.GetPrefab() != Bird || !bird.GetVec3(Home, out Vector3 center)) return;
        ZDO? rock = Perch(center);
        if (rock == null || !Read(rock).Awake || !Birds.TryGetValue(rock.m_uid, out ZDOID current) || current != id) return;
        ZDO projectile = ZDOMan.instance.GetZDO(shot);
        if (projectile != null && projectile.GetPrefab() != ProjectileName.GetStableHashCode()) return;
        flights.Launch(sender, id, shot, Time.time);
    }

    private static void Hit(long sender, ZDOID shot, ZDOID target, Vector3 point)
    {
        if (!flights.Consume(sender, shot, Time.time, out ZDOID id)) return;
        ZDO grave = ZDOMan.instance.GetZDO(target);
        ZDO bird = ZDOMan.instance.GetZDO(id);
        if (grave == null || grave.GetPrefab() != Grave || bird == null ||
            !bird.GetVec3(Home, out Vector3 center)) return;
        Vector3 delta = grave.GetPosition()-center;
        ZDO? rock = Perch(center);
        if (rock == null || !Birds.TryGetValue(rock.m_uid, out ZDOID current) || current != id ||
            Mathf.Abs(global::Utils.DistanceXZ(center, grave.GetPosition()) - ChoosingState.Radius) > .1f ||
            !(Vector3.Distance(point, grave.GetPosition()) <= ChoosingState.HitTolerance)) return;
        int index = Index(delta);
        ChoosingState before = Read(rock), after = before.Hit(index);
        if (before.Bits == after.Bits) return;
        rock.Set(State, after.Bits);
        rock.Set(Release + index, ZNet.instance.GetTime().Ticks);
    }
}

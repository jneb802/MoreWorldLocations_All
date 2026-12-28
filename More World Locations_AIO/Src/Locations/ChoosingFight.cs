using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using static More_World_Locations_AIO.ChoosingServer;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class ChoosingFight
{
    internal static Vector3 Rest(Vector3 center) => center + new Vector3(-30.56f, 18.44f, 17.95f);

    // A missing anchor during streaming must never let an early hit through.
    private static bool Bound(Character character, out ChoosingState state)
    {
        state = default;
        ZDO zdo = character.m_nview?.GetZDO()!;
        if (zdo == null || zdo.GetPrefab() != Bird || !zdo.GetVec3(Home, out Vector3 center)) return false;
        ZDO? rock = Perch(center);
        if (rock != null) state = Read(rock);
        return true;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(MonsterAI), "UpdateSleep")]
    private static bool Guard(MonsterAI __instance)
    {
        Character bird = __instance.m_character;
        if (!Bound(bird, out ChoosingState state)) return true;
        Vector3 center = bird.m_nview.GetZDO().GetVec3(Home, Vector3.zero);
        Vector3 delta = bird.transform.position - center;
        if (!state.Awake) __instance.Sleep();
        else if (__instance.IsSleeping())
        {
            __instance.Wakeup();
            __instance.SetAlerted(true);
            __instance.SetTarget(Player.GetClosestPlayer(center + Vector3.up * ChoosingState.Height,
                ChoosingState.Summit + 1));
        }

        if (!state.Awake || delta.magnitude > ChoosingState.Boundary)
        {
            Vector3 p = state.Awake ? center + delta.normalized * (ChoosingState.Boundary - 1) : Rest(center);
            bird.m_body.position = p;
            bird.m_body.linearVelocity = Vector3.zero;
        }
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Character), "OnDeath")]
    private static void Killed(Character __instance)
    {
        if (Bound(__instance, out ChoosingState state) && state.Vulnerable &&
            __instance.m_nview.IsOwner() && __instance.GetHealth() <= 0)
            ZRoutedRpc.instance.InvokeRoutedRPC(Victory, __instance.GetZDOID(), LootPoint(__instance));
    }

    private static Vector3 LootPoint(Character bird)
    {
        // Only the simulator can check the loaded floor under the bird.
        Vector3 center = bird.m_nview.GetZDO().GetVec3(Home, Vector3.zero);
        Vector3 point = bird.transform.position;
        Vector3 summit = center + Vector3.up * ChoosingState.Height;
        if (global::Utils.DistanceXZ(point, center) > ChoosingState.Summit - 1) return summit;
        for (int i = -1; i <= 1; i++)
        {
            Vector3 p = bird.transform.position + Vector3.right * i;
            Vector3 floor = p;
            ZoneSystem.instance.GetGroundData(ref floor, out Vector3 normal, out _, out _, out Heightmap map);
            if (!map || normal.y < .9f || map.GetLava(floor) > .1f || Mathf.Abs(floor.y - summit.y) > 2 ||
                !ZoneSystem.instance.FindFloor(p, out float height) || height > floor.y + .5f) return summit;
            if (i == 0) point.y = floor.y;
        }
        return point;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Character), "RPC_Damage")]
    private static bool Shield(Character __instance, HitData hit)
    {
        if (!Bound(__instance, out ChoosingState state) || state.Vulnerable) return true;
        if (__instance.m_nview.IsOwner() && hit.GetAttacker() is Player)
        {
            DamageText.instance.ShowText(DamageText.TextType.Immune, hit.m_point, "Immune");
            if (state.Shielded)
                ChoosingWard.Protect.m_hitEffects.Create(hit.m_point,
                    hit.m_dir == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(-hit.m_dir), __instance.transform);
        }
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Character), "ApplyDamage")]
    private static bool Direct(Character __instance) =>
        !Bound(__instance, out ChoosingState state) || state.Vulnerable;

    private const string SpitWeapon = "fallenvalkyrie_spit";

    // Vanilla excludes spit inside 7 m. Prefer it once ready, but let MonsterAI
    // handle sight, aim, maximum range and the current animation.
    [HarmonyPrefix, HarmonyPatch(typeof(Humanoid), "EquipBestWeapon")]
    private static bool PreferSpit(Humanoid __instance, Character targetCreature)
    {
        if (targetCreature is not Player || !Bound(__instance, out ChoosingState state) ||
            !state.Awake || !state.Shielded || __instance.InAttack()) return true;
        foreach (ItemDrop.ItemData item in __instance.GetInventory().GetAllItems())
            if (item.m_dropPrefab && item.m_dropPrefab.name == SpitWeapon &&
                Time.time - item.m_lastAttackTime >= item.m_shared.m_aiAttackInterval &&
                __instance.GetBaseAI().CanUseAttack(item))
                return __instance.GetCurrentWeapon() != item && !__instance.EquipItem(item);
        return true;
    }

    // Change only the cooldown of this weapon instance, never the shared item.
    [HarmonyPostfix, HarmonyPatch(typeof(Attack), "Start")]
    private static void Interval(bool __result, Humanoid character, ItemDrop.ItemData weapon)
    {
        if (__result && weapon.m_dropPrefab && weapon.m_dropPrefab.name == SpitWeapon &&
            Bound(character, out ChoosingState state) && state.Awake && !state.Vulnerable)
            weapon.m_lastAttackTime += ChoosingState.SpitSeconds - weapon.m_shared.m_aiAttackInterval;
    }

    internal static void Effect(string name, Vector3 point)
    {
        GameObject prefab = PrefabManager.Instance.GetPrefab(name);
        if (prefab) Object.Instantiate(prefab, point, Quaternion.identity);
    }

    // Damage is synchronous on the projectile simulator. Carry its identity
    // through the explosion too, without attributing later fires to the shot.
    internal sealed class Spit : MonoBehaviour
    {
        internal ZDOID Id;
        internal Character Owner = null!;
    }

    internal static Spit? Current;

    // The hit cloud is a separate network prefab from the damaging Aoe.
    private const string Mist = "MWL_258_SpitMist";
    private const string VanillaMist = "fx_FallenValkyrie_projectile_explosion";

    internal static void PrepareMist(PrefabManager manager)
    {
        if (manager.GetPrefab(Mist)) return;
        GameObject copy = manager.CreateClonedPrefab(Mist, VanillaMist);
        foreach (ParticleSystem particles in copy.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = particles.main;
            main.startSizeMultiplier *= ChoosingState.CloudSize;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTimeMultiplier *= ChoosingState.CloudDensity;
        }
        manager.AddPrefab(new Jotunn.Entities.CustomPrefab(copy, false));
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Projectile), "Setup")]
    private static void Fire(Projectile __instance, Character owner)
    {
        if (!owner || !__instance.name.StartsWith(ProjectileName + "(") ||
            !Bound(owner, out ChoosingState state) || !state.Awake || state.Vulnerable) return;
        Spit spit = __instance.gameObject.AddComponent<Spit>();
        spit.Id = __instance.m_nview.GetZDO().m_uid;
        spit.Owner = owner;
        EffectList.EffectData[] effects = (EffectList.EffectData[])__instance.m_hitEffects.m_effectPrefabs.Clone();
        for (int i = 0; i < effects.Length; ++i)
            if (effects[i].m_prefab && effects[i].m_prefab.name == VanillaMist)
                effects[i] = new EffectList.EffectData { m_prefab = PrefabManager.Instance.GetPrefab(Mist) };
        __instance.m_hitEffects = new EffectList { m_effectPrefabs = effects };
        ZRoutedRpc.instance.InvokeRoutedRPC(Shot, owner.GetZDOID(), spit.Id);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Aoe), "Setup")]
    private static void Cloud(Aoe __instance, Character owner)
    {
        if (!Current || Current!.Owner != owner) return;
        Spit cloud = __instance.gameObject.AddComponent<Spit>();
        cloud.Id = Current.Id;
        cloud.Owner = owner;
    }

    // All peers use the same upper bound, even if only the shooter simulates
    // the cloud. Allow the other two shots of the volley to arrive.
    internal static float ReleaseDelay()
    {
        GameObject source = PrefabManager.Instance.GetPrefab(ProjectileName);
        if (source && source.TryGetComponent(out Projectile spit) && spit.m_spawnOnHit &&
            spit.m_spawnOnHit.TryGetComponent(out Aoe cloud))
            return Mathf.Max(ChoosingState.CloudSeconds, Mathf.Max(cloud.m_ttl, cloud.m_ttlMax) + ChoosingState.VolleySeconds);
        return ChoosingState.CloudSeconds;
    }

    [HarmonyPatch]
    private static class ImpactScope
    {
        private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Projectile), "OnHit");
            yield return AccessTools.Method(typeof(Aoe), "OnHit");
        }

        private static void Prefix(Component __instance, out Spit? __state)
        {
            __state = Current;
            Current = __instance.GetComponent<Spit>();
        }

        private static void Finalizer(Spit? __state) => Current = __state;
    }
}

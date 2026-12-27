using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch(typeof(Chair))]
internal sealed class Gambler : TalkingNpc, Hoverable, Interactable
{
    // Networked furniture loads separately from the trader, in either order.
    private static readonly HashSet<Gambler> seated = new();
    private void OnEnable() => seated.Add(this);
    private void OnDisable() => seated.Remove(this);

    private static bool Occupied(Chair chair)
    {
        if (chair.m_attachAnimation != "attach_throne" || !chair.m_attachPoint) return false;
        foreach (Gambler host in seated)
            if ((host.transform.position - chair.m_attachPoint.position).sqrMagnitude < .16f) return true;
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(nameof(Chair.GetHoverText))]
    private static bool ThronePrompt(Chair __instance, ref string __result)
    {
        if (!Occupied(__instance)) return true;
        __result = "";
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(nameof(Chair.Interact))]
    private static bool ThroneUse(Chair __instance, ref bool __result)
    {
        if (!Occupied(__instance)) return true;
        __result = false;
        return false;
    }

    internal const string LocationName = "MWL_PlainsGambler1";
    internal static bool Enabled => BepinexConfigs.EnableTraders.Value == PortInit.Toggle.On &&
                                    BepinexConfigs.EnableGambler.Value == PortInit.Toggle.On;

    internal static void Attach(Location location)
    {
        Transform room = location.m_interiorTransform;
        Transform gold = room.Find("RazkGold");
        if (gold)
        {
            // Warm the hoard without changing Valheim's shared coin materials.
            MaterialPropertyBlock tint = new MaterialPropertyBlock();
            tint.SetColor("_Color", new Color(1f, 0.69f, 0.21f));
            foreach (MeshRenderer pile in gold.GetComponentsInChildren<MeshRenderer>())
                pile.SetPropertyBlock(tint);
        }
        ProtectedLocationPeacefulArea.AddPeacefulArea(room.gameObject,
            new LocationConfig { ExteriorRadius = location.m_interiorRadius });
        Transform model = room.Find("MWL_Razk");
        if (model && !model.GetComponent<Gambler>()) model.gameObject.AddComponent<Gambler>();
    }

    private readonly EffectList paid = new(), dice = new(), win = new(), large = new(), seven = new();
    private readonly EffectList surprised = new(), laugh = new();
    private float nextVoice;

    private new void Start()
    {
        base.Start();
        if (!ZNetScene.instance) return;
        foreach ((EffectList effect, string name) in new[]
        {
            (paid, "sfx_coins_placed"),
            (dice, "sfx_bones_pick"),
            (win, "sfx_coins_pile_placed"),
            (large, "sfx_coins_pile_destroyed"),
            (seven, "sfx_coins_placed"),
            (m_randomGreetFX, "sfx_goblin_idle"),
            (m_randomTalkFX, "sfx_goblin_alerted"),
            (m_randomGoodbyeFX, "sfx_goblin_idle"),
            (laugh, "sfx_goblin_idle"),
            (surprised, "sfx_goblin_alerted")
        })
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(name);
            if (prefab && prefab.GetComponent<ZSFX>())
                effect.m_effectPrefabs = new[] { new EffectList.EffectData { m_prefab = prefab } };
        }
    }

    private void Play(EffectList effect)
    {
        // These prefabs have a ZNetView. Each listener plays only their own effects.
        bool previous = ZNetView.m_forceDisableInit;
        try
        {
            ZNetView.m_forceDisableInit = true;
            effect.Create(transform.position + Vector3.up * .5f, Quaternion.identity);
        }
        finally { ZNetView.m_forceDisableInit = previous; }
    }

    protected override void PlayVoice(EffectList voice)
    {
        if (Time.unscaledTime < nextVoice) return;
        nextVoice = Time.unscaledTime + 5f;
        Play(voice);
    }

    internal void ThrowDice()
    {
        Play(paid);
        StartCoroutine(After(.1f, dice));
    }

    internal void Result(DiceRound round)
    {
        if (round.Payout == 0) StartCoroutine(After(.35f, null, laugh));
        else if (round.Payout < round.Bet) StartCoroutine(After(.35f, seven));
        else StartCoroutine(After(.35f, round.Payout >= 1000 ? large : win, surprised));
    }

    private IEnumerator After(float delay, EffectList? effect, EffectList? voice = null)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (effect != null) Play(effect);
        if (voice != null) PlayVoice(voice);
    }

    private void Awake()
    {
        m_randomGreets.Add("$razk_greet");
        m_randomTalk.Add("$razk_prompt");
        m_randomGoodbye.Add("$razk_bye");
        LookAt look = GetComponentInChildren<Animator>().gameObject.AddComponent<LookAt>();
        look.m_bodyWeight = 0f;
        // LookAt starts at the world origin and moves at most 99 m/s. From 5000 m below, it bends Razk to the floor.
        look.m_lookAtPoint = transform.position + transform.forward * 3f + Vector3.up;
    }

    public string GetHoverName() => Localization.instance.Localize("$razk_name");
    public float GetHoverOffset() => 0f;

    public string GetHoverText() => Localization.instance.Localize(
        "$razk_name\n[<color=yellow><b>$KEY_Use</b></color>] $razk_play");

    public bool Interact(Humanoid character, bool hold, bool alt)
    {
        if (!hold && character == Player.m_localPlayer && !DiceWindow.Visible)
        {
            m_animator.SetTrigger("Talk");
            DiceWindow.Open(this);
        }
        return false;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
}

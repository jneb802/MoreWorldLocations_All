using Jotunn.Configs;
using UnityEngine;

namespace More_World_Locations_AIO;

internal sealed class Gambler : TalkingNpc, Hoverable, Interactable
{
    internal const string LocationName = "MWL_PlainsGambler1";
    internal static readonly bool BundleInstalled = false;
    internal static bool Enabled => BundleInstalled && BepinexConfigs.EnableTraders.Value == PortInit.Toggle.On &&
                                    BepinexConfigs.EnableGambler.Value == PortInit.Toggle.On;

    internal static void Attach(Location location)
    {
        Transform room = location.m_interiorTransform;
        ProtectedLocationPeacefulArea.AddPeacefulArea(room.gameObject,
            new LocationConfig { ExteriorRadius = location.m_interiorRadius });
        Transform model = room.Find("MWL_Razk");
        if (model && !model.GetComponent<Gambler>()) model.gameObject.AddComponent<Gambler>();
    }

    private void Awake()
    {
        m_randomGreets.Add("$razk_greet");
        m_randomTalk.Add("$razk_prompt");
        m_randomGoodbye.Add("$razk_bye");
        if (!GetComponentInChildren<LookAt>())
            GetComponentInChildren<Animator>().gameObject.AddComponent<LookAt>();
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

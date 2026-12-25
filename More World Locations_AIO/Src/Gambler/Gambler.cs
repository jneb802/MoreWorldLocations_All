using Jotunn.Configs;
using UnityEngine;

namespace More_World_Locations_AIO;

internal sealed class Gambler : TalkingNpc, Hoverable, Interactable
{
    internal const string LocationName = "MWL_PlainsGambler1";
    internal static bool Enabled => BepinexConfigs.EnableTraders.Value == PortInit.Toggle.On &&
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

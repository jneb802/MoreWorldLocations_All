using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace More_World_Locations_AIO;

public abstract class TalkingNpc : MonoBehaviour
{
    public float m_standRange = 15f;
    public float m_greetRange = 5f;
    public float m_byeRange = 5f;
    public float m_hideDialogDelay = 5f;
    public float m_randomTalkInterval = 30f;
    public float m_dialogHeight = 1.5f;
    protected List<string> m_randomTalk = new();
    protected List<string> m_randomGreets = new();
    protected List<string> m_randomGoodbye = new();
    public EffectList m_randomTalkFX = new();
    public EffectList m_randomGreetFX = new();
    public EffectList m_randomGoodbyeFX = new();
    public bool m_didGreet;
    public bool m_didGoodbye;
    public Animator m_animator = null!;
    public LookAt m_lookAt = null!;
    private static readonly int stand = Animator.StringToHash("Stand");

    protected void Start()
    {
        m_animator = GetComponentInChildren<Animator>();
        m_lookAt = GetComponentInChildren<LookAt>();
        InvokeRepeating(nameof(RandomTalk), m_randomTalkInterval, m_randomTalkInterval);
    }

    protected void Update()
    {
        if (!Player.m_localPlayer) return;
        Player? closestPlayer = Player.GetClosestPlayer(transform.position, Mathf.Max(m_byeRange + 3f, m_standRange));
        if (closestPlayer)
        {
            float distance = Vector3.Distance(closestPlayer.transform.position, transform.position);
            if (distance < (double)m_standRange)
            {
                m_animator.SetBool(stand, true);
                m_lookAt?.SetLoockAtTarget(closestPlayer.GetHeadPoint());
            }

            if (!m_didGreet && distance < (double)m_greetRange)
            {
                m_didGreet = true;
                Say(m_randomGreets, "Greet");
                PlayVoice(m_randomGreetFX);
            }

            if (!m_didGreet || m_didGoodbye || distance <= (double)m_byeRange)
                return;
            m_didGoodbye = true;
            Say(m_randomGoodbye, "Greet");
            PlayVoice(m_randomGoodbyeFX);
        }
        else
        {
            m_animator.SetBool(stand, false);
            m_lookAt?.ResetTarget();
        }
    }

    protected virtual void PlayVoice(EffectList voice) => voice.Create(transform.position, Quaternion.identity);

    public void RandomTalk()
    {
        if (!Player.m_localPlayer || !m_animator.GetBool(stand) || StoreGui.IsVisible() || DiceWindow.Visible || !Player.IsPlayerInRange(transform.position, m_greetRange)) return;
        Say(m_randomTalk, "Talk");
        PlayVoice(m_randomTalkFX);
    }

    public void Say(List<string> texts, string trigger)
    {
        Say(texts[Random.Range(0, texts.Count)], trigger);
    }

    public void Say(string text, string trigger)
    {
        Chat.instance.SetNpcText(gameObject, Vector3.up * m_dialogHeight, 20f, m_hideDialogDelay, "", text, false);
        if (trigger.Length <= 0) return;
        m_animator.SetTrigger(trigger);
    }
}

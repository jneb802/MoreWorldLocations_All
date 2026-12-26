namespace More_World_Locations_AIO;

public class PortTrader : TalkingNpc
{
    public void Awake()
    {
        for (int i = 1; i <= 8; i++)
        {
            m_randomTalk.Add($"$msg_randomPortTalk_{i}");
            m_randomGreets.Add($"$msg_randomGreet_{i}");
            m_randomGoodbye.Add($"$msg_randomGoodbye_{i}");
        }
    }
}

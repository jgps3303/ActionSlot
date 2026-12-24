/// <summary>鍊金術士：依本場練成次數給格擋。</summary>
public class Fortress : CardData
{
    public Fortress()
    {
        cardName = "Fortress";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int g = Alchemy.TransmutedThisBattle * baseMagicNumber;
        if (g > 0) p.GainGuard(g);
    }
}

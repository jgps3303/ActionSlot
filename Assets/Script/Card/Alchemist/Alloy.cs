/// <summary>鍊金術士：依槽中秘銀數加格擋（本卡的秘銀打出後才放入）。</summary>
public class Alloy : CardData
{
    public Alloy()
    {
        cardName = "Alloy";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        p.GainGuard(baseGuard + baseMagicNumber * Alchemy.Count("B"));
    }
}

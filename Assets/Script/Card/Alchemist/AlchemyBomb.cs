/// <summary>鍊金術士：依本場捨棄數造成傷害。</summary>
public class AlchemyBomb : CardData
{
    public AlchemyBomb()
    {
        cardName = "AlchemyBomb";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        ApplyFireEnchant(p, e);
        HitFor(p, e, Alchemy.DiscardedThisBattle * baseMagicNumber);
    }
}

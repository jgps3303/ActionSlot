/// <summary>鍊金術士：依目前格擋值造成傷害。</summary>
public class ShieldBash : CardData
{
    public ShieldBash()
    {
        cardName = "ShieldBash";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        ApplyFireEnchant(p, e);
        HitFor(p, e, p.health.Guard * baseMagicNumber / 100);
    }
}

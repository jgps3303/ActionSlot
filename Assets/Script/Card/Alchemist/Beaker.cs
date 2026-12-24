/// <summary>鍊金術士：素材槽滿時加傷（本卡的硫磺打出後才放入）。</summary>
public class Beaker : CardData
{
    public Beaker()
    {
        cardName = "Beaker";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        ApplyFireEnchant(p, e);
        HitFor(p, e, baseDamage + (Alchemy.IsFull ? baseMagicNumber : 0));
    }
}

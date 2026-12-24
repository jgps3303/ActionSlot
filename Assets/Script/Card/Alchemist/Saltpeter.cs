/// <summary>鍊金術士：依槽中硫磺數加傷（本卡的硫磺打出後才放入）。</summary>
public class Saltpeter : CardData
{
    public Saltpeter()
    {
        cardName = "Saltpeter";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        ApplyFireEnchant(p, e);
        HitFor(p, e, baseDamage + baseMagicNumber * Alchemy.Count("A"));
    }
}

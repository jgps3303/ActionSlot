/// <summary>鍊金術士：傷害＝目前格擋值。</summary>
public class MithrilHammer : CardData
{
    public MithrilHammer()
    {
        cardName = "MithrilHammer";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        ApplyFireEnchant(p, e);
        HitFor(p, e, p.health.Guard);
    }
}

/// <summary>鍊金術士：傷害＋灼傷。</summary>
public class FireBottle : CardData
{
    public FireBottle()
    {
        cardName = "FireBottle";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.Burn, baseMagicNumber);
    }
}

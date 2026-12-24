/// <summary>鍊金術士：能力卡（效果 SilverWard，觸發在 AlchemyPowers）。</summary>
public class SilverWard : CardData
{
    public SilverWard()
    {
        cardName = "SilverWard";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.SilverWard, baseMagicNumber);
    }
}

/// <summary>鍊金術士：能力卡（效果 LivingMetal，觸發在 AlchemyPowers）。</summary>
public class LivingMetal : CardData
{
    public LivingMetal()
    {
        cardName = "LivingMetal";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.LivingMetal, baseMagicNumber);
        AlchemyPowers.SetLivingMetalThreshold(baseMagicNumber2);
    }
}

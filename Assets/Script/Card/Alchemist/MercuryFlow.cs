/// <summary>鍊金術士：能力卡（效果 MercuryFlow／升級版 MercuryFlowPlus，觸發在 AlchemyPowers）。</summary>
public class MercuryFlow : CardData
{
    public MercuryFlow()
    {
        cardName = "MercuryFlow";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, upgraded || tempUpgraded ? EffectController.EffectId.MercuryFlowPlus : EffectController.EffectId.MercuryFlow, baseMagicNumber);
    }
}

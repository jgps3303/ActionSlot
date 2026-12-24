/// <summary>鍊金術士：能力卡（效果 PerpetualMotion，觸發在 AlchemyPowers）。</summary>
public class PerpetualMotion : CardData
{
    public PerpetualMotion()
    {
        cardName = "PerpetualMotion";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.PerpetualMotion, baseMagicNumber);
    }
}

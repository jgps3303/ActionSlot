/// <summary>鍊金術士：能力卡（效果 Formula，觸發在 AlchemyPowers）。</summary>
public class Formula : CardData
{
    public Formula()
    {
        cardName = "Formula";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.Formula, baseMagicNumber);
    }
}

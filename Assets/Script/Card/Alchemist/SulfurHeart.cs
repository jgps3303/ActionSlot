/// <summary>鍊金術士：能力卡（效果 SulfurHeart，觸發在 AlchemyPowers）。</summary>
public class SulfurHeart : CardData
{
    public SulfurHeart()
    {
        cardName = "SulfurHeart";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.SulfurHeart, baseMagicNumber);
    }
}

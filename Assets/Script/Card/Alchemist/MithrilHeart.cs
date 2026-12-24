/// <summary>鍊金術士：能力卡（效果 MithrilHeart，觸發在 AlchemyPowers）。</summary>
public class MithrilHeart : CardData
{
    public MithrilHeart()
    {
        cardName = "MithrilHeart";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.MithrilHeart, baseMagicNumber);
    }
}

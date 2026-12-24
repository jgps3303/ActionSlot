/// <summary>鍊金術士：能力卡（效果 TransmuteCircle，觸發在 AlchemyPowers）。</summary>
public class TransmuteCircle : CardData
{
    public TransmuteCircle()
    {
        cardName = "TransmuteCircle";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.TransmuteCircle, 1);
    }
}

/// <summary>鍊金術士：能力卡（效果 GateOfTruth，觸發在 AlchemyPowers）。</summary>
public class GateOfTruth : CardData
{
    public GateOfTruth()
    {
        cardName = "GateOfTruth";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.GateOfTruth, baseMagicNumber);
    }
}

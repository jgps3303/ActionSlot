/// <summary>鍊金術士：下回合行動槽（同 SoothThroat）。</summary>
public class Accelerate : CardData
{
    public Accelerate()
    {
        cardName = "Accelerate";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.NextTurnSlot, baseMagicNumber);
    }
}

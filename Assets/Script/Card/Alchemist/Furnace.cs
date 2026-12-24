/// <summary>鍊金術士：能力卡（效果 Furnace，觸發在 AlchemyPowers）。</summary>
public class Furnace : CardData
{
    public Furnace()
    {
        cardName = "Furnace";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.Furnace, baseMagicNumber);
    }
}

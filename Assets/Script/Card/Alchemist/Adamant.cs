/// <summary>鍊金術士：能力卡（效果 Adamant，觸發在 AlchemyPowers）。</summary>
public class Adamant : CardData
{
    public Adamant()
    {
        cardName = "Adamant";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.Adamant, baseMagicNumber);
    }
}

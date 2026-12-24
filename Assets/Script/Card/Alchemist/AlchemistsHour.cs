/// <summary>鍊金術士：能力卡（效果 AlchemistsHour，觸發在 AlchemyPowers）。</summary>
public class AlchemistsHour : CardData
{
    public AlchemistsHour()
    {
        cardName = "AlchemistsHour";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.AlchemistsHour, baseAdvance);
    }
}

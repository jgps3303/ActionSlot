/// <summary>鍊金術士：能力卡（效果 Goggles，觸發在 AlchemyPowers）。</summary>
public class Goggles : CardData
{
    public Goggles()
    {
        cardName = "Goggles";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.Goggles, 1);
        Alchemy.NotifyChanged();   // 面板的自損預覽
    }
}

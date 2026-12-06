/// <summary>鍊金術士：捨棄最舊的 1 個元素（基底 Use 抽牌）。</summary>
public class Distill : CardData
{
    public Distill()
    {
        cardName = "Distill";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run("element_discard(oldest)", p);
        base.Use(p, e);
    }
}

/// <summary>鍊金術士：傷害＋捨棄最舊元素（本卡的硫磺在打出後才放入）。</summary>
public class Overheat : CardData
{
    public Overheat()
    {
        cardName = "Overheat";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        BattleCommands.Run("element_discard(oldest)", p);
    }
}

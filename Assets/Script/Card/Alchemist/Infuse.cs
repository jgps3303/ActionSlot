/// <summary>鍊金術士：最新的元素獲得活性。</summary>
public class Infuse : CardData
{
    public Infuse()
    {
        cardName = "Infuse";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run("element_trait(Active, newest)", p);
        base.Use(p, e);
    }
}

/// <summary>鍊金術士：所有元素獲得純化。</summary>
public class Intuition : CardData
{
    public Intuition()
    {
        cardName = "Intuition";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run("element_trait(Pure, all)", p);
    }
}

/// <summary>鍊金術士：所有元素獲得不穩定。</summary>
public class Flashover : CardData
{
    public Flashover()
    {
        cardName = "Flashover";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run("element_trait(Unstable, all)", p);
    }
}

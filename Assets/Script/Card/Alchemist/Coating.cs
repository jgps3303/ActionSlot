/// <summary>鍊金術士：格擋＋最新元素基礎值。</summary>
public class Coating : CardData
{
    public Coating()
    {
        cardName = "Coating";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        BattleCommands.Run($"element_base({baseMagicNumber}, newest)", p);
    }
}

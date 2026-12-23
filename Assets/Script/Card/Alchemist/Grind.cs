/// <summary>鍊金術士：最新的元素基礎值 +magic。</summary>
public class Grind : CardData
{
    public Grind()
    {
        cardName = "Grind";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"element_base({baseMagicNumber}, newest)", p);
    }
}

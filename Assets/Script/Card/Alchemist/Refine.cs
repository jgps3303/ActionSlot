/// <summary>鍊金術士：素材槽中所有元素基礎值 +magic。</summary>
public class Refine : CardData
{
    public Refine()
    {
        cardName = "Refine";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"element_base({baseMagicNumber}, all)", p);
    }
}

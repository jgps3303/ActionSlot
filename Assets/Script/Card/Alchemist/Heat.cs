/// <summary>鍊金術士：槽中辰砂基礎值 +magic。</summary>
public class Heat : CardData
{
    public Heat()
    {
        cardName = "Heat";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"element_base({baseMagicNumber}, C)", p);
    }
}

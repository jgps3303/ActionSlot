/// <summary>鍊金術士：槽中秘銀基礎值 +magic。</summary>
public class Cooldown : CardData
{
    public Cooldown()
    {
        cardName = "Cooldown";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"element_base({baseMagicNumber}, B)", p);
    }
}

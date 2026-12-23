/// <summary>鍊金術士：本場戰鬥所有元素基礎值 +magic。</summary>
public class Affinity : CardData
{
    public Affinity()
    {
        cardName = "Affinity";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"alchemy_base(all, {baseMagicNumber})", p);
    }
}

/// <summary>鍊金術士：本場硫磺基礎值 +magic。</summary>
public class SulfurRefine : CardData
{
    public SulfurRefine()
    {
        cardName = "SulfurRefine";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"alchemy_base(A, {baseMagicNumber})", p);
    }
}

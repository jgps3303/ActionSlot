/// <summary>鍊金術士：本場秘銀基礎值 +magic。</summary>
public class SilverForge : CardData
{
    public SilverForge()
    {
        cardName = "SilverForge";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"alchemy_base(B, {baseMagicNumber})", p);
    }
}

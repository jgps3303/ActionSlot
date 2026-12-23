/// <summary>鍊金術士：本場辰砂基礎值 +magic。</summary>
public class CinnabarRefine : CardData
{
    public CinnabarRefine()
    {
        cardName = "CinnabarRefine";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"alchemy_base(C, {baseMagicNumber})", p);
    }
}

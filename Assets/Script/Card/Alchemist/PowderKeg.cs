/// <summary>鍊金術士：全體大傷害，自損。</summary>
public class PowderKeg : CardData
{
    public PowderKeg()
    {
        cardName = "PowderKeg";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        BattleCommands.Run($"lose_hp({baseMagicNumber})", p);
    }
}

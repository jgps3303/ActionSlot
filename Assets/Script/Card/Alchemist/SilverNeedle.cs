/// <summary>鍊金術士：傷害＋格擋（ENEMY 目標的基底 Use 不給格擋，這裡補）。</summary>
public class SilverNeedle : CardData
{
    public SilverNeedle()
    {
        cardName = "SilverNeedle";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.GainGuard(baseGuard);
    }
}

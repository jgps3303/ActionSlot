/// <summary>鍊金術士：全體傷害＋灼傷。</summary>
public class SulfurDust : CardData
{
    public SulfurDust()
    {
        cardName = "SulfurDust";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        foreach (var en in LiveEnemies()) AddEffect(en, EffectController.EffectId.Burn, baseMagicNumber);
    }
}

/// <summary>鍊金術士：傷害＋破甲。</summary>
public class AcidSplash : CardData
{
    public AcidSplash()
    {
        cardName = "AcidSplash";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.ArmorBreak, baseDuration, baseDuration);
    }
}

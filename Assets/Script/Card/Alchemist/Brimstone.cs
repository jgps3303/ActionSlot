/// <summary>鍊金術士：傷害；本回合練成過則易傷。</summary>
public class Brimstone : CardData
{
    public Brimstone()
    {
        cardName = "Brimstone";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        bool hot = Alchemy.TransmutedThisTurn > 0;
        base.Use(p, e);
        if (hot) AddEffect(e, EffectController.EffectId.Fragile, baseDuration, baseDuration);
    }
}

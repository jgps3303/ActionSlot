/// <summary>鍊金術士：格擋＋反傷到下次行動。</summary>
public class Mirror : CardData
{
    public Mirror()
    {
        cardName = "Mirror";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Thorns, baseMagicNumber, 1);   // Thorns 在回合開始倒數：撐到下次行動
    }
}

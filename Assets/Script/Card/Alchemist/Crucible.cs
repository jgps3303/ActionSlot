/// <summary>鍊金術士：能力卡（效果 Crucible，觸發在 AlchemyPowers）。</summary>
public class Crucible : CardData
{
    public Crucible()
    {
        cardName = "Crucible";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.Crucible, baseMagicNumber);
        Alchemy.NotifyChanged();   // 面板改顯示格數
    }
}

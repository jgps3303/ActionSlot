/// <summary>鍊金術士：現在就從牌庫取出要抽的牌、帶素材的標記減格數，下回合加入手牌。</summary>
public class Experiment : CardData
{
    public Experiment()
    {
        cardName = "Experiment";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var dm = p.DM;
        if (dm == null) return;
        foreach (var d in dm.TakeFromDeck(baseDraw))
        {
            if (!string.IsNullOrWhiteSpace(d.alchemy)) d.costMod += baseMagicNumber;
            dm.QueueCreateCardToHandNextTurn(d);
        }
    }
}

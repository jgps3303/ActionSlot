/// <summary>鍊金術士：從棄牌堆選 1 張，下回合加入手牌（出牌結算會等選完）。</summary>
public class Rewind : CardData
{
    public Rewind()
    {
        cardName = "Rewind";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var dm = p.DM;
        if (dm == null) return;
        var pile = dm.currentDeck.throwPile;
        var cands = new System.Collections.Generic.List<CardData>(pile);
        bool opened = BattleHUD.PickCard(cands, Loc.Get("ui.pick.rewind", "回溯：選擇1張行動卡（下回合加入手牌）"), d =>
        {
            if (pile.Remove(d)) dm.QueueCreateCardToHandNextTurn(d);
        });
        if (!opened) BattleHUD.Toast(Loc.Get("ui.pickNone", "沒有可選的行動卡"));
    }
}

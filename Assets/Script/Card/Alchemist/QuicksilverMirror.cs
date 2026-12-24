/// <summary>鍊金術士：選 1 張手牌，下回合加入它的複製（帶[消耗]）。</summary>
public class QuicksilverMirror : CardData
{
    public QuicksilverMirror()
    {
        cardName = "QuicksilverMirror";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var dm = p.DM;
        if (dm == null) return;
        var cands = new System.Collections.Generic.List<CardData>();
        foreach (var go in dm.currentDeck.hand) { var x = DeckManager.DataOf(go); if (x != null && x != this) cands.Add(x); }
        bool opened = BattleHUD.PickCard(cands, Loc.Get("ui.pick.mirror", "水銀鏡：選擇1張手牌複製（下回合加入手牌）"), d =>
        {
            var copy = CardFactory.CreateCard(d.cardName);
            if (copy == null) return;
            if (d.upgraded) copy.Upgrade();
            copy.actionType = ActionType.CONSUMABLE;
            dm.QueueCreateCardToHandNextTurn(copy);
        });
        if (!opened) BattleHUD.Toast(Loc.Get("ui.pickNone", "沒有可選的行動卡"));
    }
}

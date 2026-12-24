/// <summary>鍊金術士：練成；有組合才抽牌（不呼叫基底 Use）。</summary>
public class ChainReaction : CardData
{
    public ChainReaction()
    {
        cardName = "ChainReaction";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        bool combo = Alchemy.CurrentCombo != null;
        BattleHUD.Toast(Alchemy.Transmute(p));
        if (combo) p.TurnAddCard(baseDraw);
    }
}

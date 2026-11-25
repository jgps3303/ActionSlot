using UnityEngine;

public class DragonBless : CardData
{
    public DragonBless()
    {
        cardName = "DragonBless";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        p.TurnAddCard(baseDraw);
        AddEffect(p, EffectController.EffectId.NextTurnStrength, baseMagicNumber); // 下回合開始轉為3臨時力量
        p.AdjustTimeLine(baseAdvance, true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, p, baseAdvance, true);
    }
}

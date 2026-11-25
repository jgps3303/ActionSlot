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
}

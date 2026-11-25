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
        p.TurnAddCard(1);
        AddEffect(p, EffectController.EffectId.NextTurnStrength, 3); // 下回合開始轉為3臨時力量
        p.AdjustTimeLine(10f, true);
    }
}

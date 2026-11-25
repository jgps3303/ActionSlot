using UnityEngine;

public class Campfire : CardData
{
    public Campfire()
    {
        cardName = "Campfire";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        // 前奏：下回合額外抽牌（原本寫在入槽時，打出後會被收回而永遠不生效）
        if (isPrelude) p.TurnAddCard(baseMagicNumber2);
        base.Use(p, e);
        p.health.Heal(baseMagicNumber);
    }
}

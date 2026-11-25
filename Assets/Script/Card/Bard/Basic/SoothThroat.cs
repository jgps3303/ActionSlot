using UnityEngine;

public class SoothThroat : CardData
{
    public SoothThroat()
    {
        cardName = "SoothThroat";
        cardDisplayName = "潤喉";
        cardDiscription = "獲得6點格擋值，下回合獲得額外1行動槽";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseGuard = 6;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.NextTurnSlot, 1, 1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
    }
}

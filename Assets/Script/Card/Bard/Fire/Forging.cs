using UnityEngine;

public class Forging : CardData
{
    private int value = 1;
    public Forging()
    {
        cardName = "Forging";
        cardDisplayName = "鍛造";
        cardDiscription = "在本場戰鬥中升級打出的下"+value+"張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Forge, value, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        value = 2;
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        value = 2;
    }
}

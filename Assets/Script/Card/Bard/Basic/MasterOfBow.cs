using UnityEngine;

public class MasterOfBow : CardData
{
    public MasterOfBow()
    {
        cardName = "MasterOfBow";
        cardDisplayName = "弓術大師";
        cardDiscription = "回合開始時將1張帶有射擊的行動卡加入手中，其容量為0";
        UpgradeDiscription = "升級後+[固有]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.EPIC;

        cost = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.MasterOfBow, 1, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        tags |= CardTag.Innate;
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        tags |= CardTag.Innate;
    }
}

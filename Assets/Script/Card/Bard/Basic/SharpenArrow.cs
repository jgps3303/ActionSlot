using UnityEngine;

public class SharpenArrow : CardData
{
    public SharpenArrow()
    {
        cardName = "SharpenArrow";
        cardDisplayName = "擦亮箭頭";
        baseMagicNumber = 1;
        cardDiscription = "獲得" + baseMagicNumber + "點力量";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.Strength, baseMagicNumber, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeMagicNumber(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeMagicNumber(1);
    }
}

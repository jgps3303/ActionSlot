using UnityEngine;

public class FireEnchant : CardData
{
    public FireEnchant()
    {
        cardName = "FireEnchant";
        cardDisplayName = "箭矢附魔-火";
        cardDiscription = "攻擊行動卡命中時給予目標1層灼傷";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;
        p.FireEnchant = true;
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(1);
    }
}

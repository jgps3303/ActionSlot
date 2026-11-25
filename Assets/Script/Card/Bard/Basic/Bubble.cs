using UnityEngine;

public class Bubble : CardData
{
    public Bubble()
    {
        cardName = "Bubble";
        cardDisplayName = "泡泡";
        cardDiscription = "造成3點傷害，將這張行動卡放回抽牌堆頂部";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 0;
        baseDamage = 3;
        baseAttackTime = 1;

        specialType = SpecialType.BOUNCE;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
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

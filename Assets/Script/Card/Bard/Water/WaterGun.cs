using UnityEngine;

public class WaterGun : CardData
{
    public WaterGun()
    {
        cardName = "WaterGun";
        cardDisplayName = "水槍";
        cardDiscription = "[前奏：獲得1臨時行動槽]造成9點傷害，下回合額外抽取2張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseDamage = 9;
        baseAttackTime = 1;
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot += 1;
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot -= 1;
        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 2;
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0); // upgrade -1 => cost 0
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}

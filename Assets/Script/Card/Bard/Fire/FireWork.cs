using UnityEngine;

public class FireWork : CardData
{
    public FireWork()
    {
        cardName = "FireWork";
        cardDisplayName = "煙火";
        cardDiscription = "造成4點傷害，給予7層灼傷";
        UpgradeDiscription = "[前奏：行動槽增加1]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseDamage = 4;
        baseAttackTime = 1;
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;

        if (p != null)
        {
            p.actionBarManager.turnExtraSlot += 1;
            hasAppliedInitialEffect = true;
        }
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;

        if (p != null)
        {
            p.actionBarManager.turnExtraSlot -= 1;
        }

        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (e == null) return;

        var ec = e.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Burn, 7, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(2);
    }
}

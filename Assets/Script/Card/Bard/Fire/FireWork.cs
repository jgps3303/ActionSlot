using UnityEngine;

public class FireWork : CardData
{
    public FireWork()
    {
        cardName = "FireWork";
        cardClass = CardClass.BARD;
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        // 前奏只在升級後才有（原本未檢查，沒升級也會觸發）
        if (hasAppliedInitialEffect || !(upgraded || tempUpgraded)) return;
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
            ec.Apply(EffectController.EffectId.Burn, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}

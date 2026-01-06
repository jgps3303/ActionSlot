using UnityEngine;

public class Magma : CardData
{
    public int mult = 2;
    public Magma()
    {
        cardName = "Magma";
        cardDisplayName = "熔岩";
        cardDiscription = "[消耗][前奏：給予3層灼傷]將目標的灼傷翻"+mult+"倍";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
        actionType = ActionType.CONSUMABLE;
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;
        if (e == null) return;

        AddEffect(e, EffectController.EffectId.Burn, 3, -1, BuffStackType.StackValue);
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (e == null) return;

        var ec = e.GetComponent<EffectController>();
        if (ec != null)
            AdjustBurnTotal(ec, -3);

        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e == null) return;
        var ec = e.GetComponent<EffectController>();
        if (ec == null) return;
        float burn = ec.Total(EffectController.EffectId.Burn);
        if (burn <= 0) return;
        mult = (upgraded || tempUpgraded) ? 3 : 2;
        ec.Remove(EffectController.EffectId.Burn);
        ec.Apply(EffectController.EffectId.Burn, burn * mult, -1, BuffStackType.StackValue);
    }

    // 把 Burn 的「總量」加減（用於撤銷前奏的 +3）
    private void AdjustBurnTotal(EffectController ec, float delta)
    {
        float burn = ec.Total(EffectController.EffectId.Burn);
        burn += delta;

        ec.Remove(EffectController.EffectId.Burn);
        if (burn > 0)
            ec.Apply(EffectController.EffectId.Burn, burn, -1, BuffStackType.StackValue);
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

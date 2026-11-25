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

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e == null) return;
        var ec = e.GetComponent<EffectController>();
        if (ec == null) return;
        // 前奏：先給予3層灼傷（再一起翻倍）
        if (isPrelude)
            ec.Apply(EffectController.EffectId.Burn, 3);
        float burn = ec.Total(EffectController.EffectId.Burn);
        if (burn <= 0) return;
        mult = (upgraded || tempUpgraded) ? 3 : 2;
        ec.Remove(EffectController.EffectId.Burn);
        ec.Apply(EffectController.EffectId.Burn, burn * mult, -1, BuffStackType.StackValue);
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

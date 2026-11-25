using UnityEngine;

public class MoonLightWolf : SummonData
{
    public MoonLightWolf()
    {
        MaxHp = 20;
        baseSpeed = 120f;
    }

    public override void TurnStart()
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0) return;

        var target = enemies[Random.Range(0, enemies.Count)];
        if (target == null) return;
        int dmg = Combat.Outgoing(this, 1);
        target.TakeDamage(dmg);
        target.AdjustTimeLine(-15f, false);
    }

    public override void OnDeathEffect()
    {
        owner.AdjustTimeLine(20f, false);
        var ec = owner.GetComponent<EffectController>();
        ec.Apply(EffectController.EffectId.Strength, 2, 1, BuffStackType.StackValue);
    }
}

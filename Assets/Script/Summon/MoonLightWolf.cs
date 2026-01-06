using UnityEngine;

public class MoonLightWolf : SummonData
{
    public MoonLightWolf()
    {
        MaxHp = 20;
        baseSpeed = 0.8f;
    }

    public override void TurnStart()
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0) return;

        var target = enemies[Random.Range(0, enemies.Count)];
        if (target == null) return;

        int strength = 0;
        var ec = GetComponent<EffectController>();
        if (ec != null) strength = Mathf.RoundToInt(ec.Total(EffectController.EffectId.Strength));

        int dmg = 1 + strength;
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

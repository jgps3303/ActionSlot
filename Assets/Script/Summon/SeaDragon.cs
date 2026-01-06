using UnityEngine;

public class SeaDragon : SummonData
{
    public SeaDragon()
    {
        MaxHp = 50;
        baseSpeed = 0.2f;
        
    }

    public override void TurnStart()
    {
         int strength = 0;
        var ec = GetComponent<EffectController>();
        if (ec != null) strength = Mathf.RoundToInt(ec.Total(EffectController.EffectId.Strength));

        int dmg = 15 + strength;

        GameObject[] enemyObjs = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (var obj in enemyObjs)
        {
            var em = obj.GetComponent<EnemyManager>();
            if (em == null) continue;
            em.TakeDamage(dmg);
        }
    }
    public override void OnDeathEffect()
    {
        var ec = owner.GetComponent<EffectController>();
        ec.Apply(EffectController.EffectId.NextTurnSlot, 2, -1, BuffStackType.StackValue);
    }
}

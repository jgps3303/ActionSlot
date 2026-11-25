using UnityEngine;

public class SeaDragon : SummonData
{
    public SeaDragon()
    {
        MaxHp = 50;
        baseSpeed = 20f;
        
    }

    public override void TurnStart()
    {
        int dmg = Combat.Outgoing(this, 15);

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

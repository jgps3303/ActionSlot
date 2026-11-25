using UnityEngine;

public class WaterFighter : SummonData
{
    public WaterFighter()
    {
        MaxHp = 20;
        baseSpeed = 50f;
    }

    public override void TurnStart()
    {
        // if (owner.performing != true)
        // {
        //     Death();
        // }
        // else
        // {
            // Debug.Log("in perform");
        // }
        int dmg = Combat.Outgoing(this, 5);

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
        Debug.Log("is death");
    }
}

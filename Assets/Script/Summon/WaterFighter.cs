using UnityEngine;

public class WaterFighter : SummonData
{
    public WaterFighter()
    {
        MaxHp = 20;
        baseSpeed = 0.5f;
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
        int strength = 0;
        var ec = GetComponent<EffectController>();
        if (ec != null) strength = Mathf.RoundToInt(ec.Total(EffectController.EffectId.Strength));

        int dmg = 5 + strength;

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

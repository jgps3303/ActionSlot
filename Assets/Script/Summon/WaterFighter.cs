using UnityEngine;

public class WaterFighter : SummonData
{
    public WaterFighter()
    {
        MaxHp = 20;
        speed = 0.5f;
        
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
            GameObject[] enemy = GameObject.FindGameObjectsWithTag("Enemy");
            foreach (var target in enemy)
            {
                EnemyManager EM = target.GetComponent<EnemyManager>();
                EM.enemyData.TakeDamage(5);
            }
        // }
    }
    public override void OnDeathEffect()
    {
        Debug.Log("not in perform");
    }
}

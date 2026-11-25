using UnityEngine;

public class WaterGuardian : SummonData
{
    public WaterGuardian()
    {
        MaxHp = 30;
        baseSpeed = 50f;
        
    }

    public override void TurnStart()
    {

    }
    public override void OnDeathEffect()
    {
        Debug.Log("is death");
    }
}

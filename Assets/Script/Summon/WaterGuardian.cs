using UnityEngine;

public class WaterGuardian : SummonData
{
    public WaterGuardian()
    {
        MaxHp = 30;
        speed = 0.5f;
        
    }

    public override void TurnStart()
    {

    }
    public override void OnDeathEffect()
    {
        Debug.Log("not in perform");
    }
}

using UnityEngine;

public class Shoot : CardData
{
    public Shoot()
    {
        cardName = "Shoot";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTCK;
        cost = 1;
        baseDamage = 30;
    }
    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        Debug.Log("Damage");
    }
}

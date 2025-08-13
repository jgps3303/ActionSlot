using UnityEngine;

public class TwineShot : CardData
{
    public TwineShot()
    {
        cardName = "TwineShot";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTCK;
        cost = 2;
        baseDamage = 5;
    }
    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        e.ApplyBuff("Speed", -0.05f, 1);
        e.AdjustTimeLine(-10f, false);
        Debug.Log("TwineShot");
    }
}

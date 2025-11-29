using UnityEngine;

public class TwineShoot : CardData
{
    public TwineShoot()
    {
        cardName = "TwineShoot";
        cardDisplayName = "纏繞射擊";
        cardDiscription = "造成13點傷害，目標減少5速度1回合，推遲行動15%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 2;
        baseDamage = 13;
        baseAttackTime = 1;
    }
    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        e.ApplyEffect("Speed", -0.05f, 1);
        e.AdjustTimeLine(-10f, false);
        Debug.Log("TwineShot");
    }
    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1);
    }
    public override void TempUpgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1);
    }
}

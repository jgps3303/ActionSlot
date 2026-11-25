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
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e,EffectController.EffectId.Speed, -5, 1);
        e.AdjustTimeLine(-15f, false);
        Debug.Log("TwineShot");
    }
    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1);
    }
    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}

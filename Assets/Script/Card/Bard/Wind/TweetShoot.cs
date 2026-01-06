using UnityEngine;

public class TweetShoot : CardData
{
    public TweetShoot()
    {
        cardName = "TweetShoot";
        cardDisplayName = "鳥鳴射擊";
        cardDiscription = "造成6點傷害，目標失去3點力量1回合";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
        baseDamage = 6;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.Strength, -3, 1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(3);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(3);
    }
}

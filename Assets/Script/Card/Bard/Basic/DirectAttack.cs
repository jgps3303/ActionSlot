using UnityEngine;

public class DirectAttack : CardData
{
    private static int Count = 0;

    public DirectAttack()
    {
        cardName = "DirectAttack";
        cardDisplayName = "直擊";
        cardDiscription = "造成7點傷害，本場戰鬥中每使用1次直擊所有直擊額外造成3傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseDamage = 7;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int bonusDamage = Count * 3;
        int totalDamage = baseDamage + bonusDamage;
        var ec = p.GetComponent<EffectController>();
        int Strength = Mathf.RoundToInt(ec.Total(EffectController.EffectId.Strength));
        e.TakeDamage(totalDamage + Strength);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(2);
    }
}

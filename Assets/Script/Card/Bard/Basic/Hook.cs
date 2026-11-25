using UnityEngine;

public class Hook : CardData
{
    private float delay = 15f;

    public Hook()
    {
        cardName = "Hook";
        cardDisplayName = "鉤索";
        cardDiscription = "造成3點傷害，推遲目標行動15%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 0;

        baseDamage = 3;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        e.AdjustTimeLine(delay, false);
    }

    public override void Upgrade()
    {
        base.Upgrade();
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
    }
}

using UnityEngine;

public class ReBorn : CardData
{
    public ReBorn()
    {
        cardName = "ReBorn";
        cardDisplayName = "重生";
        cardDiscription = "給予指定召喚物歸來效果，並對其造成10點傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALLY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
    }

    public override void UseS(PlayerData p, SummonData s)
    {
        if (p == null || s == null) return;

        AddEffect(s, EffectController.EffectId.Reborn, 1, -1, BuffStackType.StackValue);

        // 依你 Summon 的受傷接口調整
        s.TakeDamage(10, p.gameObject);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}

using UnityEngine;

public class Encourage : CardData
{
    private int value = 2;
    public Encourage()
    {
        cardName = "Encourage";
        cardDisplayName = "鼓舞";
        cardDiscription = "所有召喚物獲得2點力量，行動提前10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ALLY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null || p.summons == null || p.summons.Count == 0) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var summon = p.summons[i];
            if (summon == null) continue;

            var ec = summon.GetComponent<EffectController>();
            if (ec != null)
                ec.Apply(EffectController.EffectId.Strength, value, -1, BuffStackType.StackValue);

            summon.AdjustTimeLine(10f, false);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        value = 4;
        cardDiscription = "所有召喚物獲得4點力量，行動提前10%";
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        value = 4;
        cardDiscription = "所有召喚物獲得4點力量，行動提前10%";
    }
}

using UnityEngine;

public class Sparkle : CardData
{
    public Sparkle()
    {
        cardName = "Sparkle";
        cardDisplayName = "火花";
        cardDiscription = "[消耗][前奏：下回合將本行動卡的複製放入手中]造成5點傷害，給予目標1點灼傷";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;

        cost = 1;
        baseDamage = 5;
        baseAttackTime = 1;

        actionType = ActionType.CONSUMABLE;
    }

    public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        isPrelude = isFirstPosition;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (isPrelude && p != null && p.DM != null)
        {
            CardData copy = CardFactory.CreateCard(cardName);
            if (upgraded) copy.Upgrade();
            if (tempUpgraded) copy.TempUpgrade();

            p.DM.QueueCreateCardToHandNextTurn(copy);
        }

        base.Use(p, e);
        if (e != null)
        {
            AddEffect(e, EffectController.EffectId.Burn, 1, -1, BuffStackType.StackValue);
        }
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

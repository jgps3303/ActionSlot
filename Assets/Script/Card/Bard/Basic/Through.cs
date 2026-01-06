using UnityEngine;

public class Through : CardData
{
    public Through()
    {
        cardName = "Through";
        cardDisplayName = "先發制人";
        cardDiscription = "對所有敵人造成抽牌堆剩餘行動卡數的傷害";
        UpgradeDiscription = "[固有]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int damage = CountActionCardsInDrawPile(p);

        int strengthBonus = 0;
        var ec = p != null ? p.GetComponent<EffectController>() : null;
        if (ec != null)
            strengthBonus = Mathf.RoundToInt(ec.Total(EffectController.EffectId.Strength));

        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null) continue;

            enemy.TakeDamage(damage + strengthBonus);

            if (p != null && p.FireEnchant)
                AddEffect(enemy, EffectController.EffectId.Burn, 1, -1, BuffStackType.StackValue);
        }
    }

    private int CountActionCardsInDrawPile(PlayerData p)
    {
        var dm = p != null ? p.DM : null;
        var pile = dm != null ? dm.currentDeck.drawPile : null;
        if (pile == null) return 0;

        int count = 0;
        for (int i = 0; i < pile.Count; i++)
        {
            var prefab = pile[i];
            if (prefab == null) continue;

            var display = prefab.GetComponent<CardDisplay>();
            if (display == null) continue;

            if (display.CtypeDisplay != CardDisplay.cardtypeDisplay.MATERIAL)
                count++;
        }
        return count;
    }

    public override void Upgrade()
    {
        base.Upgrade();
        tags |= CardTag.Innate;
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        tags |= CardTag.Innate;
    }
}

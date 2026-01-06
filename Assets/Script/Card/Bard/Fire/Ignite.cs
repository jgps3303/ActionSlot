using UnityEngine;

public class Ignite : CardData
{
    public Ignite()
    {
        cardName = "Ignite";
        cardDisplayName = "點燃";
        cardDiscription = "給予敵人1層點燃效果";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            AddEffect(enemy, EffectController.EffectId.Ignite, 1, -1, BuffStackType.StackValue);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        cost = 0;
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        cost = 0;
    }
}

using UnityEngine;

public class WaterMelody : CardData
{
    public WaterMelody()
    {
        cardName = "WaterMelody";
        cardDisplayName = "水色旋律";
        cardDiscription = "獲得1召喚物上限";
        UpgradeDiscription = "[固有]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.EPIC;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (p != null)
            p.maxSummons += 1;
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

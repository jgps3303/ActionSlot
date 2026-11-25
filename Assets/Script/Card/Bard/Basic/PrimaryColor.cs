using UnityEngine;

public class PrimaryColor : CardData
{
    public PrimaryColor()
    {
        cardName = "PrimaryColor";
        cardDisplayName = "三原色";
        cardDiscription = "回合開始時將1張隨機的行動卡加入手中，其佔用格數為1並擁有[消耗]";
        UpgradeDiscription = "[固有]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cost = 3;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.PrimaryColor, 1f, -1);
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

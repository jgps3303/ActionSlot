using UnityEngine;

public class SongPreparing : CardData
{
    public SongPreparing()
    {
        cardName = "SongPreparing";
        cardDisplayName = "演奏準備";
        cardDiscription = "下回合將抽牌堆中隨機1張演奏行動卡加入手中";
        UpgradeDiscription = "[固有]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.SongPreparing, 1, 1, BuffStackType.StackValue);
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

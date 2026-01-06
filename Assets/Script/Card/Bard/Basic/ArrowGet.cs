using UnityEngine;

public class ArrowGet : CardData
{
    public ArrowGet()
    {
        cardName = "ArrowGet";
        cardDisplayName = "取箭";
        cardDiscription = "下回合額外抽取1張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseDraw = 1;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDraw(1);
    }
    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDraw(1);
    }
    
    // public override void InitialEffect(PlayerData p, EnemyData e = null)
    // {
    //     var hand = p.DM.currentDeck.hand;
    //     foreach (GameObject card in hand)
    //     {
    //         CardAction cardAction = card.GetComponent<CardAction>();
    //         var cardData = cardAction.cardData;
    //         cardData.cost = 0;
    //     }
    //     hasAppliedInitialEffect = true;
    // }
    // public override void ResetInitialEffect(PlayerData p, EnemyData e = null)
    // {
    //     if (hasAppliedInitialEffect)
    //     {


    //         hasAppliedInitialEffect = false;
    //     }
    // }
    // public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    // {
    //         ActionBarManager actionBarManager = p.actionBarManager;
    //     if (position < actionBarManager.ActionSlot.Count - 1)
    //     {
    //         CardData cardData = actionBarManager.ActionSlot[position + 1].cardData;
    //         cardData.TempUpgrade();
    //     }
    // }
}

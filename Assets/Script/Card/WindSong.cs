using UnityEngine;

public class WindSong : CardData
{
    public WindSong()
    {
        cardName = "WindSong";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cost = 3;
    }

    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        GameObject cardObject = p.DM.currentDeck.hand.Find(card => card.GetComponent<CardDisplay>().cardName == cardName);
        p.Performing(3, "WindSong", cardObject);
        p.ApplyBuff("Speed", 2.5f, 3,BuffStackType.StackValue);
        p.ApplyBuff("ActionSlot", 1, 3,BuffStackType.StackValue);
    }
}
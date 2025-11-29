using UnityEngine;

public class WindSong : CardData
{
    public WindSong()
    {
        cardName = "WindSong";
        cardDisplayName = "風之歌";
        cardDiscription = "[演奏]演奏[風之歌]4回合";
        UpgradeDiscription = "[前奏：獲得1臨時行動槽]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cost = 3;
    }

    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        GameObject cardObject = p.DM.currentDeck.hand.Find(card => card.GetComponent<CardDisplay>().cardName == cardName);
        p.Performing(4, "WindSong", cardObject, SongType.WindSong);
        p.ApplyEffect("Speed", 0.25f, 4,BuffStackType.StackValue);
        p.ApplyEffect("ActionSlot", 1, 4,BuffStackType.StackValue);
    }
}
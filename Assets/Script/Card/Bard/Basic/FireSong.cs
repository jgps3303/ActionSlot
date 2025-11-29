using UnityEngine;

public class FireSong : CardData
{
    public FireSong()
    {
        cardName = "FireSong";
        cardDisplayName = "火之歌";
        cardDiscription = "[演奏]演奏[火之歌]4回合";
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
        p.Performing(3, "FireSong", cardObject, SongType.FireSong);
        p.ApplyEffect("Strength", 3f, -1,BuffStackType.StackValue);
        p.ApplyEffect("Speed", -0.1f, 4,BuffStackType.StackValue);
    }
}
using UnityEngine;

public class Storm : CardData
{
    public Storm()
    {
        cardName = "Storm";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        var tl = Object.FindAnyObjectByType<TimeLineManager>();
        if (tl != null)
            tl.ResetAllProgress(offsetCurrentTurnActor: true);
    }
}

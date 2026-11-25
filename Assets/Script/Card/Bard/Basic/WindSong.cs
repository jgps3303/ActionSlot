using UnityEngine;

public class WindSong : CardData
{
    public WindSong()
    {
        cardName = "WindSong";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        GameObject cardObject = p.DM.currentDeck.hand.Find(card => card.GetComponent<CardDisplay>().cardName == cardName);
        p.Performing(4, "WindSong", cardObject, SongType.WindSong);
        AddEffect(p,EffectController.EffectId.Speed, 100, 4,BuffStackType.StackValue);
        AddEffect(p,EffectController.EffectId.ActionSlot, 1, 4,BuffStackType.StackValue);
    }
}
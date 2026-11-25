using UnityEngine;

public class FireSong : CardData
{
    public FireSong()
    {
        cardName = "FireSong";
        // UpgradeDiscription = "[前奏：獲得1臨時行動槽]";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        GameObject cardObject = p.DM.currentDeck.hand.Find(card => card.GetComponent<CardDisplay>().cardName == cardName);
        p.Performing(4, "FireSong", cardObject, SongType.FireSong);
        AddEffect(p, EffectController.EffectId.Strength, 3, 4); // 與演奏同為4回合
        AddEffect(p, EffectController.EffectId.Speed, -10, 4,BuffStackType.StackValue);
    }
}
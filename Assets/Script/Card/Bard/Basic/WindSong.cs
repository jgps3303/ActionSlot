using UnityEngine;

public class WindSong : CardData
{
    public WindSong()
    {
        cardName = "WindSong";
        cardClass = CardClass.BARD;
    }

    // 升級後前奏：獲得1臨時行動槽（入槽型前奏）
    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect || !(upgraded || tempUpgraded)) return;
        if (p == null || p.actionBarManager == null) return;
        p.actionBarManager.turnExtraSlot += 1;
        hasAppliedInitialEffect = true;
    }
    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (p == null || p.actionBarManager == null) return;
        p.actionBarManager.turnExtraSlot -= 1;
        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        GameObject cardObject = p.DM.currentDeck.hand.Find(card => card.GetComponent<CardDisplay>().cardName == cardName);
        p.Performing(baseDuration, "WindSong", cardObject, SongType.WindSong);
        AddEffect(p,EffectController.EffectId.Speed, baseMagicNumber, baseDuration,BuffStackType.StackValue);
        AddEffect(p,EffectController.EffectId.ActionSlot, baseMagicNumber2, baseDuration,BuffStackType.StackValue);
    }
}
using UnityEngine;

public class FireSong : CardData
{
    public FireSong()
    {
        cardName = "FireSong";
        // UpgradeDiscription = "[前奏：獲得1臨時行動槽]";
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
        p.Performing(baseDuration, "FireSong", cardObject, SongType.FireSong);
        AddEffect(p, EffectController.EffectId.Strength, baseMagicNumber, baseDuration);
        AddEffect(p, EffectController.EffectId.Speed, -baseMagicNumber2, baseDuration,BuffStackType.StackValue);
    }
}
/// <summary>鍊金術士：前奏：入槽第一格時 +magic 臨時行動槽（同 MakingArrow 寫法）。</summary>
public class Stimulant : CardData
{
    public Stimulant()
    {
        cardName = "Stimulant";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect || p == null || p.actionBarManager == null) return;
        p.actionBarManager.turnExtraSlot += baseMagicNumber;
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect || p == null || p.actionBarManager == null) return;
        p.actionBarManager.turnExtraSlot = UnityEngine.Mathf.Max(0, p.actionBarManager.turnExtraSlot - baseMagicNumber);
        hasAppliedInitialEffect = false;
    }
}

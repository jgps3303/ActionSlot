using UnityEngine;

public class Draw : CardData
{
    public Draw()
    {
        cardName = "drawCard";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cost = 1;
        baseDraw = 1;
    }
    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);

    }
    public override void InitialEffect(PlayerData p, EnemyData e = null)
    {
        Debug.Log("SLOT+1");
        p.ApplyBuff("ActionSlot", 1f, 1,BuffStackType.StackValue);
        hasAppliedInitialEffect = true;
    }
    public override void ResetInitialEffect(PlayerData p, EnemyData e = null)
    {
        if (hasAppliedInitialEffect)
        {
            Debug.Log("clear");
            p.ApplyBuff("ActionSlot", -1f, 1,BuffStackType.StackValue);
            hasAppliedInitialEffect = false;
        }
    }
    public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {

    }
}

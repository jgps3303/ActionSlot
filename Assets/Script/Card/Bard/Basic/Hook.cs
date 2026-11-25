using UnityEngine;

public class Hook : CardData
{

    public Hook()
    {
        cardName = "Hook";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        e.AdjustTimeLine(-baseAdvance, false);   // 推遲（原本正數＝把敵人往前推）
    }
}

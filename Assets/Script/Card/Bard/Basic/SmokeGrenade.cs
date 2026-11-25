using UnityEngine;

public class SmokeGrenade : CardData
{

    public SmokeGrenade()
    {
        cardName = "SmokeGrenade";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies != null && enemies.Count > 0)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null) continue;
                enemy.AdjustTimeLine(-baseAdvance, false);   // 推遲（原本正數＝把敵人往前推）
            }
        }

        p.AdjustTimeLine(baseAdvance2, true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        foreach (var en in LiveEnemies()) Shift(s, en, -baseAdvance, false);
        Shift(s, p, baseAdvance2, true);
    }
}

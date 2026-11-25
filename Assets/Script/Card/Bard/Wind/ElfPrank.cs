using UnityEngine;

public class ElfPrank : CardData
{
    public ElfPrank()
    {
        cardName = "ElfPrank";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;

        var enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0) return;

        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null) continue;
            AddEffect(enemy, EffectController.EffectId.Weak, baseMagicNumber, baseMagicNumber, BuffStackType.ExtendDuration);
            enemy.AdjustTimeLine(-baseAdvance, false);   // 推遲（原本正數＝把敵人往前推）
        }
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        foreach (var en in LiveEnemies()) Shift(s, en, -baseAdvance, false);
    }
}

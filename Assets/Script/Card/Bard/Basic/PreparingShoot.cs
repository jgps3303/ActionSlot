using UnityEngine;

public class PreparingShoot : CardData
{
    public PreparingShoot()
    {
        cardName = "PreparingShoot";
        cardClass = CardClass.BARD;

    }

    public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        isPrelude = isFirstPosition;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (isPrelude)
            AddEffect(p, EffectController.EffectId.Strength, 1f, 1, BuffStackType.StackValue); // 臨時=1回合

        base.Use(p, e);
    }
}

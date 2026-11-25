using UnityEngine;

public class FireBall : CardData
{
    public FireBall()
    {
        cardName = "FireBall";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (e == null) return;

        var ec = e.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Burn, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}

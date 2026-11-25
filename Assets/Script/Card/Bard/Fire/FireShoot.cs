using UnityEngine;

public class FireShoot : CardData
{
    public FireShoot()
    {
        cardName = "FireShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (e == null) return;

        var ec = e.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Burn, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}

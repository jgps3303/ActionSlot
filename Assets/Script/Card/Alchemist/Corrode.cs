/// <summary>鍊金術士：多段，每段弱點（單體多段由 CardAction 逐段呼叫 ApplyHit，所以覆寫 ApplyHit）。</summary>
public class Corrode : CardData
{
    public Corrode()
    {
        cardName = "Corrode";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void ApplyHit(PlayerData player, EnemyManager enemy)
    {
        base.ApplyHit(player, enemy);
        if (enemy != null && !enemy.IsDead) AddEffect(enemy, EffectController.EffectId.WeakPoint, baseMagicNumber);
    }
}

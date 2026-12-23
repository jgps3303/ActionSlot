/// <summary>鍊金術士：所有敵人虛弱。</summary>
public class StinkBomb : CardData
{
    public StinkBomb()
    {
        cardName = "StinkBomb";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        foreach (var en in LiveEnemies()) AddEffect(en, EffectController.EffectId.Weak, baseDuration, baseDuration);
    }
}

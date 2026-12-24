/// <summary>鍊金術士：依各敵人灼傷層數造成傷害。</summary>
public class Hellfire : CardData
{
    public Hellfire()
    {
        cardName = "Hellfire";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        foreach (var en in System.Linq.Enumerable.ToList(LiveEnemies()))
        {
            int burn = UnityEngine.Mathf.RoundToInt(en.effects.Total(EffectController.EffectId.Burn));
            if (burn > 0) HitFor(p, en, burn * baseMagicNumber);
        }
    }
}

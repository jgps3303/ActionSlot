/// <summary>鍊金術士：格擋＋移除負面效果。</summary>
public class Neutralize : CardData
{
    public Neutralize()
    {
        cardName = "Neutralize";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        int n = baseMagicNumber;
        foreach (var id in p.effects.ActiveIds())
        {
            if (n <= 0) break;
            if (!EffectDefs.Get(id).isDebuff) continue;
            p.effects.Remove(id);
            n--;
        }
    }
}

/// <summary>鍊金術士：捨棄所有硫磺，每個對所有敵人造成傷害。</summary>
public class Detonate : CardData
{
    public Detonate()
    {
        cardName = "Detonate";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int n = Alchemy.Discard("A", Alchemy.MaxSlots);
        for (int i = 0; i < n; i++)
            foreach (var en in System.Linq.Enumerable.ToList(LiveEnemies())) HitFor(p, en, baseDamage);
    }
}

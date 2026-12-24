/// <summary>鍊金術士：捨棄全部，每個給格擋。</summary>
public class Solidify : CardData
{
    public Solidify()
    {
        cardName = "Solidify";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int n = Alchemy.Discard("all");
        for (int i = 0; i < n; i++) p.GainGuard(baseMagicNumber);
    }
}

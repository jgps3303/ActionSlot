/// <summary>鍊金術士：最新 magic 個元素獲得易燃（本卡的硫磺打出後才放入，不受影響）。</summary>
public class Flammable : CardData
{
    public Flammable()
    {
        cardName = "Flammable";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        Alchemy.AddTraitNewest("Flammable", baseMagicNumber);
    }
}

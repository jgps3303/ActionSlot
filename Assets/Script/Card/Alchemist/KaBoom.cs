/// <summary>鍊金術士：練成，傷害翻倍。</summary>
public class KaBoom : CardData
{
    public KaBoom()
    {
        cardName = "KaBoom";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleHUD.Toast(Alchemy.Transmute(p, new TransmuteOptions { damageMultiplier = 2 }));
    }
}

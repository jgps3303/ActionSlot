/// <summary>鍊金術士：0 格練成。</summary>
public class InstantWork : CardData
{
    public InstantWork()
    {
        cardName = "InstantWork";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleHUD.Toast(Alchemy.Transmute(p));
    }
}

/// <summary>鍊金術士：練成，依造成傷害給格擋。</summary>
public class MirrorWork : CardData
{
    public MirrorWork()
    {
        cardName = "MirrorWork";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var opt = new TransmuteOptions();
        BattleHUD.Toast(Alchemy.Transmute(p, opt));
        if (opt.damageDealt > 0) p.GainGuard(opt.damageDealt);
    }
}

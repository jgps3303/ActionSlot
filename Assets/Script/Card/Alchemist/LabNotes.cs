/// <summary>鍊金術士：下回合多抽＋開局捨棄（同豪邁）。</summary>
public class LabNotes : CardData
{
    public LabNotes()
    {
        cardName = "LabNotes";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (p.DM != null) p.DM.extraTurnThrow += baseMagicNumber;
    }
}

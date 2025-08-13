using UnityEngine;

public enum CardType
{
    ATTCK,
    SKILL,
    POWER,
    MATERIAL
}
public enum CardTarget
{
    NONE,
    SELF,
    ENEMY,
    ALL_ENEMY
}
public enum CardClass
{
    BARD,
    ALCHEMIST
}
public class CardData
{
    public int cost, baseDamage, baseGuard, baseDraw, baseDiscard, baseheal, baseMagicNumber;
    public string cardName;
    public CardTarget cardTarget;
    public CardClass cardClass;
    public CardType cardType;
    public bool hasAppliedInitialEffect = false;
    public virtual void Use(PlayerData p, EnemyData e)
    {
        switch (cardTarget)
        {
            case CardTarget.SELF:
                ApplyEffects(p);
                break;
            case CardTarget.ENEMY:
                ApplyEffects(e);
                break;
            case CardTarget.ALL_ENEMY:
                ApplyEffects(e);
                break;
        }
    }
    protected virtual void ApplyEffects(PlayerData player)
    {
        if (baseDraw > 0)
        {
            player.TurnAddCard(baseDraw);
        }
        if (baseGuard > 0)
        {
            player.GainGuard(baseGuard);
        }
    }
    protected virtual void ApplyEffects(EnemyData enemy)
    {
        if (baseDamage > 0)
        {
            enemy.TakeDamage(baseDamage);
        }
        
    }
    public virtual void InitialEffect(PlayerData p, EnemyData e)
    {

    }
    public virtual void ResetInitialEffect(PlayerData p, EnemyData e)
    {

    }
    public virtual void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        // 默認不做任何事，未實現的卡牌無效果
    }
}

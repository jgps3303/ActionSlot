using UnityEngine;

public enum CardType
{
    ATTACK,
    SKILL,
    POWER,
    MATERIAL
}
public enum ActionType
{
    NORMAL,
    CONSUMABLE,
}
public enum SpecialType
{
    NONE,
    BOUNCE
}
public enum CardTarget
{
    NONE,
    SELF,
    ENEMY,
    ALL_ENEMY,
    ALLY,
    ALL_ALLY
}
public enum CardClass
{
    BARD,
    ALCHEMIST
}
public enum CardRarity
{
    BASIC,
    NORMAL,
    RARE,
    EPIC
}
public class CardData
{
    public int cost, baseDamage, baseGuard, baseDraw, baseDiscard, baseheal, baseMagicNumber;
    public string cardName;
    public CardTarget cardTarget;
    public CardClass cardClass;
    public CardType cardType;
    public CardRarity cardRarity;
    public ActionType actionType = ActionType.NORMAL;
    public bool hasAppliedInitialEffect = false;
    public bool upgraded = false;
    public bool tempUpgraded = false;
    public bool consumable = false;
    private int originalCost, originalDamage, originalGuard, originalDraw, originalMagicNumber;
    public CardData()
    {
        SaveOriginalValues();
    }


    private void SaveOriginalValues()
    {
        originalCost = cost;
        originalDamage = baseDamage;
        originalGuard = baseGuard;
        originalDraw = baseDraw;
        originalMagicNumber = baseMagicNumber;
    }
    public virtual void Upgrade()
    {
        if (!upgraded)
        {
            upgraded = true;
        }
    }
    public virtual void TempUpgrade()
    {
        if (!tempUpgraded)
        {
            tempUpgraded = true;

        }
    }
    public virtual void ResetTempUpgrade()
    {
        if (tempUpgraded)
        {
            tempUpgraded = false;
            cost = originalCost;
            baseDamage = originalDamage;
            baseGuard = originalGuard;
            baseDraw = originalDraw;
            baseMagicNumber = originalMagicNumber;
        }
    }
    protected void UpgradeName()
    {
        if (!cardName.EndsWith("+"))
            cardName += "+";
    }

    protected void UpgradeDamage(int amount) => baseDamage += amount;
    protected void UpgradeGuard(int amount) => baseGuard += amount;
    protected void UpgradeDraw(int amount) => baseDraw += amount;
    protected void UpgradeMagicNumber(int amount) => baseMagicNumber += amount;
    protected void UpgradeBaseCost(int newCost) => cost = newCost;
    public virtual void Use(PlayerData p, EnemyData e)
    {
        switch (cardTarget)
        {
            case CardTarget.SELF:
                ApplyEffects(p);
                break;
            case CardTarget.ENEMY:
                if (cardType == CardType.ATTACK & p.FireEnchant)
                {
                    e.ApplyEffect("Burn", 1, 1, BuffStackType.StackValue);
                }
                ApplyEffects(p,e);
                break;
            case CardTarget.ALL_ENEMY:
            if (cardType == CardType.ATTACK & p.FireEnchant)
                {
                    e.ApplyEffect("Burn", 1, 1, BuffStackType.StackValue);
                }
                ApplyEffects(p,e);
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
    protected virtual void ApplyEffects(PlayerData player, EnemyData enemy)
    {
        int finalDamage = 0;
        if (player.Effects.ContainsKey("Strength"))
        {
            finalDamage = (int)player.Effects["Strength"][0].value;
        }
        if (baseDamage > 0)
        {
            enemy.TakeDamage(baseDamage + finalDamage);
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
        
    }
}

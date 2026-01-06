using UnityEngine;

public enum CardType { ATTACK, SKILL, POWER, MATERIAL }
public enum ActionType { NORMAL, CONSUMABLE }
public enum SpecialType { NONE, BOUNCE }
public enum CardTarget { NONE, SELF, ENEMY, ALL_ENEMY, ALLY, ALL_ALLY }
public enum CardClass { BARD, ALCHEMIST }
public enum CardRarity { BASIC, NORMAL, RARE, EPIC }
public enum CardTag
{
    None   = 0,
    Innate = 1 << 0,
    Retain = 1 << 1,
    Bounce = 1 << 2,
}

public class CardData
{
    public int cost, baseDamage, baseGuard, baseDraw, baseDiscard, baseheal, baseMagicNumber;
    public int baseAttackTime = 1;

    public string cardName;
    public string cardDisplayName;
    public string cardDiscription;
    public string UpgradeDiscription;

    public CardTarget cardTarget;
    public CardClass cardClass;
    public CardType cardType;
    public CardRarity cardRarity;
    public bool innate = false;
    public SpecialType specialType = SpecialType.NONE;
    public ActionType actionType = ActionType.NORMAL;
    public CardTag tags = CardTag.None;

    public bool hasAppliedInitialEffect = false;
    public bool upgraded = false;
    public bool tempUpgraded = false;
    public bool consumable = false;
    public bool isPrelude = false;
    public bool isFinale = false;

    private int originalCost, originalDamage, originalGuard, originalDraw, originalMagicNumber, originalAttackTime;
    private string originalName, originalDiscription;


    public CardData()
    {
        SaveOriginalValues();
    }

    private void SaveOriginalValues()
    {
        originalName = cardName;
        originalDiscription = cardDiscription;
        originalCost = cost;
        originalDamage = baseDamage;
        originalGuard = baseGuard;
        originalDraw = baseDraw;
        originalMagicNumber = baseMagicNumber;
        originalAttackTime = baseAttackTime;
    }

    public virtual void Upgrade()
    {
        if (!upgraded)
        {
            upgraded = true;
            UpgradeName();
        }
    }

    public virtual void TempUpgrade()
    {
        if (!tempUpgraded)
        {
            tempUpgraded = true;
            UpgradeName();
        }
    }

    public virtual void ResetTempUpgrade()
    {
        if (tempUpgraded)
        {
            tempUpgraded = false;
            cardName = originalName;
            cardDiscription = originalDiscription;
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

        cardDiscription += " " + UpgradeDiscription;
    }

    protected void UpgradeDamage(int amount) => baseDamage += amount;
    protected void UpgradeGuard(int amount) => baseGuard += amount;
    protected void UpgradeDraw(int amount) => baseDraw += amount;
    protected void UpgradeMagicNumber(int amount) => baseMagicNumber += amount;
    protected void UpgradeBaseCost(int newCost) => cost = newCost;
    public virtual void Use(PlayerData p, EnemyManager e)
    {
        switch (cardTarget)
        {
            case CardTarget.SELF:
                ApplyEffects(p);
                break;

            case CardTarget.ENEMY:
                if (cardType == CardType.ATTACK && p.FireEnchant && e != null)
                {
                    var ec = e.GetComponent<EffectController>();
                    if (ec != null)
                        ec.Apply(EffectController.EffectId.Burn, 1, -1, BuffStackType.StackValue);
                }

                ApplyEffects(p, e);
                break;

            case CardTarget.ALL_ENEMY:
                var allEnemies = CardAction.EnemySelector.GetAllEnemies(); // 你原本就是回傳 EnemyManager 列表
                foreach (var enemyManager in allEnemies)
                {
                    if (enemyManager == null) continue;

                    if (cardType == CardType.ATTACK && p.FireEnchant)
                    {
                        var ec = enemyManager.GetComponent<EffectController>();
                        if (ec != null)
                            ec.Apply(EffectController.EffectId.Burn, 1, -1, BuffStackType.StackValue);
                    }

                    ApplyEffects(p, enemyManager);
                }
                break;
        }
    }
    public virtual void UseS(PlayerData p, SummonData s) { }
    public virtual void ApplyEffects(PlayerData player)
    {
        if (baseDraw > 0)
            player.TurnAddCard(baseDraw);

        if (baseGuard > 0)
            player.GainGuard(baseGuard);
    }
    public virtual void ApplyEffects(EnemyManager enemy)
    {
        if (enemy == null) return;

        if (baseDamage > 0 && baseAttackTime > 0)
        {
            for (int i = 0; i < baseAttackTime; i++)
                enemy.TakeDamage(baseDamage); // 需要 EnemyManager 有 TakeDamage 轉接（我下面給你）
        }
    }
    public virtual void ApplyEffects(PlayerData player, EnemyManager enemy)
    {
        if (enemy == null) return;

        int strengthBonus = 0;
        var pec = player.GetComponent<EffectController>();
        if (pec != null)
            strengthBonus = Mathf.RoundToInt(pec.Total(EffectController.EffectId.Strength));

        if (baseDamage > 0 && baseAttackTime > 0)
        {
            for (int i = 0; i < baseAttackTime; i++)
                enemy.TakeDamage(baseDamage + strengthBonus);
        }
    }
    public virtual void InitialEffect(PlayerData p, EnemyManager e = null) { }
    public virtual void ResetInitialEffect(PlayerData p, EnemyManager e = null) { }
    public virtual void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        isPrelude = isFirstPosition;
    }
    protected EffectController EC(Component target)
    {
        return target != null ? target.GetComponent<EffectController>() : null;
    }

    protected void AddEffect(Component target, EffectController.EffectId id, float value, int duration = -1, BuffStackType stack = BuffStackType.StackValue)
    {
        if (target == null) return;

        var ec = target.GetComponent<EffectController>();
        if (ec == null) return;

        ec.Apply(id, value, duration, stack);
    }
    public bool HasTag(CardTag tag)
    {
        return (tags & tag) != 0;
    }

    public void AddTag(CardTag tag)
    {
        tags |= tag;
    }

    public void RemoveTag(CardTag tag)
    {
        tags &= ~tag;
    }
}

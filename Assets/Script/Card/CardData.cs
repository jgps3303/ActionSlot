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
    Ethereal = 1 << 3,   // [虛無]：回合結束時仍在手牌則消失（不進棄牌堆）
}

public class CardData
{
    public int cost, baseDamage, baseGuard, baseDraw, baseDiscard, baseheal, baseMagicNumber;
    public int baseAttackTime = 1;
    // 表格通用欄位（Cards.csv：magic2 / advance / advance2）
    public int baseMagicNumber2;
    public float baseAdvance, baseAdvance2;   // 時間軸百分比（推/拉條）
    public int baseDuration;                  // 效果持續回合數
    public string element;                    // basic / fire / water / wind
    public string artKey;                     // 卡圖：Resources/CardArt/<artKey>（表格 art 欄，空白＝卡牌 id）
    public string frameKey, backgroundKey;    // 單張卡覆寫外框/底的素材路徑（空白＝套 CardStyle）

    /// <summary>來源表格列（CardDatabase.Apply 設定；升級值從這裡讀）。</summary>
    public CardDatabase.Row row;
    /// <summary>說明模板（含 {damage} 等佔位符）。顯示請用 Description。</summary>
    public string descTemplate;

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

    // 臨時升級（鍛造）前的整張卡快照。不能在建構子存——基底建構子先於子類別建構子執行，那時數值都還是 0/null。
    // 用整份淺複製而非逐欄記錄：子類別自己的欄位（如 Forging.value、Hiding.advance）、tags（[固有]）也一併還原。
    private CardData _beforeTempUpgrade;

    private static readonly System.Reflection.BindingFlags AllInstance =
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

    /// <summary>正式升級：套用表格的升級欄位（up_*）。特殊升級在子類別覆寫並呼叫 base.Upgrade()。</summary>
    public virtual void Upgrade()
    {
        if (!upgraded)
        {
            upgraded = true;
            UpgradeName();
            ApplyUpgradeValues();
        }
    }

    /// <summary>臨時升級（鍛造）：與正式升級相同的數值變化，離開手牌時由 ResetTempUpgrade 還原。</summary>
    public virtual void TempUpgrade()
    {
        if (!tempUpgraded)
        {
            _beforeTempUpgrade = (CardData)MemberwiseClone();
            tempUpgraded = true;
            UpgradeName();
            ApplyUpgradeValues();
        }
    }

    /// <summary>依表格升級欄位調整數值：up_cost_to 是設定值，其餘是增減。</summary>
    protected void ApplyUpgradeValues()
    {
        if (row == null) return;
        if (row.upCostTo.HasValue) cost = row.upCostTo.Value;
        baseDamage += row.upDamage;
        baseAttackTime += row.upHits;
        baseGuard += row.upGuard;
        baseDraw += row.upDraw;
        baseMagicNumber += row.upMagic;
        baseMagicNumber2 += row.upMagic2;
        baseAdvance += row.upAdvance;
        baseAdvance2 += row.upAdvance2;
        baseDuration += row.upDuration;
        tags |= row.upTags;
    }

    /// <summary>顯示用說明：模板代入目前數值；升級後附上升級說明（如新增的前奏）。</summary>
    public string Description
    {
        get
        {
            string t = descTemplate ?? cardDiscription ?? "";
            if ((upgraded || tempUpgraded) && !string.IsNullOrEmpty(UpgradeDiscription)) t += UpgradeDiscription;
            return t.Replace("{damage}", baseDamage.ToString())
                    .Replace("{hits}", baseAttackTime.ToString())
                    .Replace("{guard}", baseGuard.ToString())
                    .Replace("{draw}", baseDraw.ToString())
                    .Replace("{magic}", baseMagicNumber.ToString())
                    .Replace("{magic2}", baseMagicNumber2.ToString())
                    .Replace("{advance}", baseAdvance.ToString("0.##"))
                    .Replace("{advance2}", baseAdvance2.ToString("0.##"))
                    .Replace("{duration}", baseDuration.ToString())
                    .Replace("{cost}", cost.ToString());
        }
    }

    /// <summary>還原臨時升級：所有欄位回到臨時升級前（離開手牌進棄牌堆/牌庫頂時呼叫）。</summary>
    public virtual void ResetTempUpgrade()
    {
        if (!tempUpgraded || _beforeTempUpgrade == null) return;
        var snap = _beforeTempUpgrade;
        for (var t = GetType(); t != null && t != typeof(object); t = t.BaseType)
            foreach (var f in t.GetFields(AllInstance | System.Reflection.BindingFlags.DeclaredOnly))
                f.SetValue(this, f.GetValue(snap));
        _beforeTempUpgrade = null;
        tempUpgraded = false;
        // 只屬於「這次出牌」的暫態一律清掉（快照可能是在入槽觸發前奏之後才拍的）
        hasAppliedInitialEffect = false;
        isPrelude = false;
        isFinale = false;
    }

    // 升級只改顯示名；cardName 是卡牌 ID（CardFactory key / prefab 名），不能動
    protected void UpgradeName()
    {
        if (cardDisplayName != null && !cardDisplayName.EndsWith("+"))
            cardDisplayName += "+";
        // 說明由 Description 依目前數值產生，不再手動接字串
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
                ApplyFireEnchant(p, e);
                ApplyEffects(p, e);
                break;

            case CardTarget.ALL_ENEMY:
                var allEnemies = CardAction.EnemySelector.GetAllEnemies();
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
                enemy.TakeDamage(baseDamage);
        }
    }
    public virtual void ApplyEffects(PlayerData player, EnemyManager enemy)
    {
        if (enemy == null) return;
        if (baseDamage > 0 && baseAttackTime > 0)
        {
            for (int i = 0; i < baseAttackTime; i++)
                ApplyHit(player, enemy);
        }
    }

    /// <summary>單次命中（含力量加成）。多段攻擊每段呼叫一次。</summary>
    public virtual void ApplyHit(PlayerData player, EnemyManager enemy)
    {
        if (enemy == null || baseDamage <= 0) return;
        enemy.TakeDamage(Combat.Outgoing(player, baseDamage), player != null ? player.gameObject : null);
    }

    /// <summary>攻擊卡在火附魔狀態下對目標上 1 層灼傷。</summary>
    public void ApplyFireEnchant(PlayerData p, EnemyManager e)
    {
        if (cardType != CardType.ATTACK || p == null || !p.FireEnchant || e == null) return;
        var ec = e.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Burn, 1, -1, BuffStackType.StackValue);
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

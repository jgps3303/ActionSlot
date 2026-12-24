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
    NoReward = 1 << 4,   // 不出現在獎勵池（未完成的卡等）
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
    public string alchemy;                    // 鍊金術士：打出後給的素材（A、A+Active、A|B、Stone），見 Alchemy.cs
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
    /// <summary>暫時的佔用格數減少（連續實驗）：只在手中有效，進棄牌堆／回牌庫頂時歸零。</summary>
    public int costMod;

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
        if (!string.IsNullOrWhiteSpace(row.upAlchemy)) alchemy = row.upAlchemy;   // 升級後的素材（整串取代）
    }

    // ---------- 說明文字 ----------
    // 排版規則：關鍵字（[固有][消耗]…）→ 前奏 → 本文 → 終曲，各自換行。
    // 關鍵字依卡牌資料產生（tags / actionType），說明文字開頭寫的關鍵字會被收進第一行，不重複顯示。
    // 關鍵字與前奏/終曲的辨識規則依「目前語言＋預設語言」產生（英文說明寫 [Prelude: …] 也能拆）
    static int rulesVersion = -1;
    static System.Text.RegularExpressions.Regex PreludeRe, FinaleRe, LeadingKeywordRe, KeywordRe;
    static readonly string[] KeywordKeys = { "Innate", "Consumable", "Ethereal", "Retain" };   // 由資料標記產生的關鍵字

    static void EnsureRules()
    {
        if (rulesVersion == Loc.Version && PreludeRe != null) return;
        rulesVersion = Loc.Version;
        string Alt(string key, string zh)
        {
            var set = new System.Collections.Generic.HashSet<string> { zh, CardDatabase.Text(key, zh) };
            return string.Join("|", System.Linq.Enumerable.Select(set, System.Text.RegularExpressions.Regex.Escape));
        }
        string Inner(string key, string zh)   // [固有] → 固有
        {
            var set = new System.Collections.Generic.HashSet<string> { zh, CardDatabase.Text(key, "[" + zh + "]").Trim('[', ']') };
            return string.Join("|", System.Linq.Enumerable.Select(set, System.Text.RegularExpressions.Regex.Escape));
        }
        PreludeRe = new(@"\[(?:" + Alt("keyword.prelude", "前奏") + @")[：:][^\]]*\]");
        FinaleRe = new(@"\[(?:" + Alt("keyword.finale", "終曲") + @")[：:][^\]]*\]");
        string kw = string.Join("|", Inner("keyword.Innate", "固有"), Inner("keyword.Consumable", "消耗"),
                                Inner("keyword.Ethereal", "虛無"), Inner("keyword.Retain", "保留"));
        LeadingKeywordRe = new(@"^\s*\[(?:" + kw + "|" + Inner("keyword.Perform", "演奏") + @")\]");
        KeywordRe = new(@"\[(?:" + kw + @")\]");
    }

    /// <summary>顯示名稱（目前語言，升級後加「+」）。</summary>
    public string DisplayName =>
        CardDatabase.Text($"card.{cardName}.name", cardDisplayName ?? cardName) + (upgraded || tempUpgraded ? "+" : "");

    public class DescParts
    {
        public readonly System.Collections.Generic.List<string> keywords = new();
        public readonly System.Collections.Generic.List<string> preludes = new();
        public readonly System.Collections.Generic.List<string> finales = new();
        public string body = "";
    }

    /// <summary>模板代入目前數值。</summary>
    string Fill(string t) => (t ?? "")
        .Replace("{damage}", baseDamage.ToString())
        .Replace("{hits}", baseAttackTime.ToString())
        .Replace("{guard}", baseGuard.ToString())
        .Replace("{draw}", baseDraw.ToString())
        .Replace("{magic}", baseMagicNumber.ToString())
        .Replace("{magic2}", baseMagicNumber2.ToString())
        .Replace("{advance}", baseAdvance.ToString("0.##"))
        .Replace("{advance2}", baseAdvance2.ToString("0.##"))
        .Replace("{duration}", baseDuration.ToString())
        .Replace("{cost}", cost.ToString());

    /// <summary>把說明拆成 關鍵字 / 前奏 / 本文 / 終曲（升級後的說明也會併入）。</summary>
    public DescParts GetDescParts()
    {
        var d = new DescParts();
        EnsureRules();
        void Kw(string k) { if (!d.keywords.Contains(k)) d.keywords.Add(k); }
        if (HasTag(CardTag.Innate)) Kw(CardDatabase.Text("keyword.Innate", "[固有]"));
        if (actionType == ActionType.CONSUMABLE) Kw(CardDatabase.Text("keyword.Consumable", "[消耗]"));
        if (HasTag(CardTag.Ethereal)) Kw(CardDatabase.Text("keyword.Ethereal", "[虛無]"));
        if (HasTag(CardTag.Retain)) Kw(CardDatabase.Text("keyword.Retain", "[保留]"));

        // 說明即時查表（切換語言後手上的卡會跟著變）
        string body = Fill(CardDatabase.Text($"card.{cardName}.desc", descTemplate ?? cardDiscription ?? ""));
        string upg = (upgraded || tempUpgraded) ? Fill(CardDatabase.Text($"card.{cardName}.upgrade", UpgradeDiscription ?? "")) : "";
        System.Text.RegularExpressions.Match m;
        while ((m = LeadingKeywordRe.Match(body)).Success) { Kw(m.Value.Trim()); body = body.Substring(m.Length); }
        upg = KeywordRe.Replace(upg, "");   // 升級加的關鍵字（如 [固有]）已由資料標記產生

        foreach (var src in new[] { body, upg })
        {
            foreach (System.Text.RegularExpressions.Match x in PreludeRe.Matches(src)) d.preludes.Add(x.Value);
            foreach (System.Text.RegularExpressions.Match x in FinaleRe.Matches(src)) d.finales.Add(x.Value);
        }
        body = FinaleRe.Replace(PreludeRe.Replace(body, ""), "");
        upg = FinaleRe.Replace(PreludeRe.Replace(upg, ""), "").Trim();
        string sep = CardDatabase.Text("ui.sentenceSep", "，");
        d.body = (body.Trim() + (upg != "" ? (body.Trim() != "" ? sep : "") + upg : "")).Trim(sep.ToCharArray()).Trim();
        return d;
    }

    // ---------- 時間軸預覽 ----------
    /// <summary>一筆推/拉條：percent 正＝提前、負＝推遲；nextTurn＝下次行動才生效；resetAll＝重置所有人（Storm）。</summary>
    public struct TimelineShift
    {
        public Unit unit;
        public float percent;
        public bool nextTurn;
        public bool resetAll;
    }

    /// <summary>
    /// 預覽這張卡對時間軸的影響（不實際執行）。會推/拉條的卡覆寫此方法，內容與 Use() 的推拉條部分一致。
    /// 隨機對象（如「隨機召喚物」）無法預覽，不列入。
    /// </summary>
    public virtual void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> shifts) { }

    protected static void Shift(System.Collections.Generic.List<TimelineShift> l, Unit u, float percent, bool nextTurn)
    {
        if (u != null && !u.IsDead) l.Add(new TimelineShift { unit = u, percent = percent, nextTurn = nextTurn });
    }

    protected static System.Collections.Generic.IEnumerable<EnemyManager> LiveEnemies()
    {
        foreach (var x in CardAction.EnemySelector.GetAllEnemies()) if (x != null && !x.IsDead) yield return x;
    }

    public bool HasPrelude => GetDescParts().preludes.Count > 0;
    public bool HasFinale => GetDescParts().finales.Count > 0;

    /// <summary>顯示用說明（純文字，已依規則換行）。</summary>
    public string Description
    {
        get
        {
            var d = GetDescParts();
            var lines = new System.Collections.Generic.List<string>();
            if (d.keywords.Count > 0) lines.Add(string.Join(" ", d.keywords));
            lines.AddRange(d.preludes);
            if (d.body != "") lines.Add(d.body);
            lines.AddRange(d.finales);
            if (!string.IsNullOrWhiteSpace(alchemy)) lines.Add(Alchemy.DescribeGrant(alchemy));   // 鍊金素材
            return string.Join("\n", lines);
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
        // 「+」由 DisplayName 依升級狀態加上（不改欄位，切換語言時才不會重複）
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

    /// <summary>以指定數值打一次（含力量／虛弱修正）。給「傷害依條件計算」的卡用（燒杯、盾擊…）。</summary>
    protected static void HitFor(PlayerData player, EnemyManager enemy, int damage)
    {
        if (enemy == null || enemy.IsDead || damage <= 0) return;
        enemy.TakeDamage(Combat.Outgoing(player, damage), player != null ? player.gameObject : null);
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

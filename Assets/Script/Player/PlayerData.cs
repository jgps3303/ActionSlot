using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public interface ITurnHooks
{
    void OnTurnStart();
    void OnTurnEnd();
}

public enum SongType
{
    WindSong,
    FireSong,
    WaterSong
}

public class PlayerData : Unit
{
    public float baseSpeed = 100f; 
    public int MaxHP = 20;
    public bool performing;
    public int SongDuration;
    public bool FireEnchant;
    public int maxSummons = 3;
    public DeckManager DM;
    public ActionBarManager actionBarManager;
    public List<SummonData> summons = new List<SummonData>();
    public RectTransform rectTransform;

    protected override float BaseSpeed => baseSpeed;
    public override string DisplayName => Loc.Get("ui.player", "玩家");

    void Start()
    {
        DM = FindAnyObjectByType<DeckManager>();
        actionBarManager = FindAnyObjectByType<ActionBarManager>();
        if (RunManager.Active)
        {
            // 冒險中：HP 跨戰鬥保留
            var run = RunManager.Instance.State;
            health.Init(run.maxHp, Hpbar);
            health.SetHp(run.hp);
        }
        else health.Init(MaxHP, Hpbar);
    }

    // 回合開始
    public override void OnTurnStart()
    {
        int sp = (effects != null) ? Mathf.RoundToInt(effects.Total(EffectController.EffectId.SongPreparing)) : 0;
        for (int i = 0; i < sp; i++)
            DM?.AddCardByNameSuffix("Song");
        if (sp > 0) effects.AdjustFirstValue(EffectController.EffectId.SongPreparing, -sp);
        int primary = (effects != null) ? Mathf.RoundToInt(effects.Total(EffectController.EffectId.PrimaryColor)) : 0;
        for (int i = 0; i < primary; i++)
            DM?.AddRandomCardToHand();
        int bow = (effects != null) ? Mathf.RoundToInt(effects.Total(EffectController.EffectId.MasterOfBow)) : 0;
        for (int i = 0; i < bow; i++)
        DM?.AddCardByNameSuffix("Shoot", forcedCost: 0);
        int NextTurnEnergy = Mathf.RoundToInt(effects.Total(EffectController.EffectId.NextTurnSlot));
        actionBarManager.turnBonusSlot += NextTurnEnergy;   // 不放 turnExtraSlot：那個會被「清空行動槽」歸零
        effects.Remove(EffectController.EffectId.NextTurnSlot);
        int nextStrength = Mathf.RoundToInt(effects.Total(EffectController.EffectId.NextTurnStrength));
        if (nextStrength != 0)
            effects.Apply(EffectController.EffectId.Strength, nextStrength, 1); // 臨時力量：本回合結束消失
        effects.Remove(EffectController.EffectId.NextTurnStrength);
        int mithril = Mathf.RoundToInt(effects.Total(EffectController.EffectId.MithrilArmor));
        if (mithril > 0) GainGuard(mithril);
        AlchemyPowers.OnTurnStart(this);   // 鍊金術士能力卡：水銀之流、煉成陣（本回合練成計數歸零）
        base.OnTurnStart(); // 灼傷結算 + 速度倒數
    }

    public override void OnTurnEnd()
    {
        base.OnTurnEnd(); // 效果回合倒數
        AlchemyPowers.OnTurnEnd(this);     // 鍊金術士能力卡：活體金屬
        if (performing)
        {
            SongDuration--;
            if (SongDuration <= 0)
            {
                performing = false;
            }
        }
    }

    public void TurnAddCard(int amount)
    {
        DM.extraTurnDraw += amount;
    }
    public void AddCard(int amount) 
    {
        DM.extraDraw += amount; 
    }
    public override void TakeDamage(int amount, GameObject attacker = null)
    {
        WaterGuardian guardian = null;
        foreach (var summon in summons)
        {
            guardian = summon as WaterGuardian;
            if (guardian != null) break;
        }
        if (guardian != null)
        {
            guardian.TakeDamage(amount, attacker);
            return;
        }

        base.TakeDamage(amount, attacker);
    }

    protected override void OnDeath()
    {
        // 玩家死亡不刪物件，勝負由 TimeLineManager 處理
        Debug.Log("Player died");
    }

    public void Performing(int duration, string deckType, GameObject usedCard, SongType songType)
    {
        performing = true;
        SongDuration = duration;
    }
    public void AddSummon(SummonData summonData)
    {
        if (summonData == null) return;
        if (summons.Count >= maxSummons)
        {
            var oldSummon = summons[0];
            if (oldSummon != null)
                oldSummon.Death();
            else
                summons.RemoveAt(0);
        }

        summons.Add(summonData);
        summonData.owner = this;
    }


    public void RemoveSummon(SummonData summonData)
    {
        summons.Remove(summonData);
    }

    // ---------- 召喚物排列 ----------
    [Header("召喚物排列")]
    [Tooltip("第一隻召喚物相對玩家（畫布座標）的位置")]
    public Vector2 summonOffset = new Vector2(190f, -20f);
    [Tooltip("召喚物之間的間距")]
    public float summonSpacing = 140f;

    /// <summary>召喚物在玩家右側排成一列（原本全部生在同一個點而重疊）。</summary>
    void LateUpdate()
    {
        if (summons.Count == 0) return;
        var canvasRt = rectTransform != null ? rectTransform.GetComponentInParent<Canvas>()?.rootCanvas.transform as RectTransform : null;
        if (canvasRt == null) return;
        if (!UIPos.TryCanvasLocal(transform, canvasRt, out var basePos)) return;
        int i = 0;
        foreach (var s in summons)
        {
            if (s == null) continue;
            var local = basePos + summonOffset + new Vector2(summonSpacing * i++, 0f);
            Vector3 world = canvasRt.TransformPoint(local);
            s.transform.position = new Vector3(world.x, world.y, s.transform.position.z);
        }
    }

    /// <summary>召喚物行動後觸發（SandCastle、PlayingWater）。對象：我方全體＝玩家＋所有召喚物。</summary>
    public void OnSummonActed(SummonData actor)
    {
        int castle = Mathf.RoundToInt(effects.Total(EffectController.EffectId.SandCastle));
        int water = Mathf.RoundToInt(effects.Total(EffectController.EffectId.PlayingWater));
        if (castle <= 0 && water <= 0) return;

        var allies = new List<Unit> { this };
        foreach (var s in summons)
            if (s != null && !s.IsDead) allies.Add(s);

        foreach (var u in allies)
        {
            if (castle > 0) u.GainGuard(3 * castle);
            if (water > 0) u.effects.Apply(EffectController.EffectId.Strength, water, 1); // 臨時力量
        }
    }

}

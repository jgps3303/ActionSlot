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

    void Start()
    {
        DM = FindAnyObjectByType<DeckManager>();
        actionBarManager = FindAnyObjectByType<ActionBarManager>();
        health.Init(MaxHP, Hpbar);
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
        actionBarManager.turnExtraSlot += NextTurnEnergy;
        effects.Remove(EffectController.EffectId.NextTurnSlot);
        int nextStrength = Mathf.RoundToInt(effects.Total(EffectController.EffectId.NextTurnStrength));
        if (nextStrength != 0)
            effects.Apply(EffectController.EffectId.Strength, nextStrength, 1); // 臨時力量：本回合結束消失
        effects.Remove(EffectController.EffectId.NextTurnStrength);
        base.OnTurnStart(); // 灼傷結算 + 速度倒數
    }

    public override void OnTurnEnd()
    {
        base.OnTurnEnd(); // 效果回合倒數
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

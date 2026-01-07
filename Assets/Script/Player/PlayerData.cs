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

public class PlayerData : MonoBehaviour, ISpeedProvider, ITurnHooks
{
    public float baseSpeed = 0.2f; 
    public int MaxHP = 20;
    public bool performing;
    public int SongDuration;
    public bool FireEnchant;
    public int maxSummons = 3;
    public Slider Hpbar;
    public DeckManager DM;
    public ActionBarManager actionBarManager;
    public TimeLineManager timeLineManager;
    public List<SummonData> summons = new List<SummonData>();
    private EffectController effects;
    public Health health;
    public RectTransform rectTransform;

    void Start()
    {
        effects = GetComponent<EffectController>();
        health = GetComponent<Health>();
        DM = FindAnyObjectByType<DeckManager>();
        actionBarManager = FindAnyObjectByType<ActionBarManager>();
        if (health != null)
        {
            health.Init(MaxHP, Hpbar);
        }
        else
        {
            if (Hpbar != null)
            {
                Hpbar.maxValue = MaxHP;
                Hpbar.value = MaxHP;
            }
        }
    }

    public float GetSpeed()
    {
        float bonus = (effects != null) ? effects.Total(EffectController.EffectId.Speed) : 0f;
        return baseSpeed + bonus;
    }

    // 回合開始
    public void OnTurnStart()
    {
        int sp = (effects != null) ? Mathf.RoundToInt(effects.Total(EffectController.EffectId.SongPreparing)) : 0;
        for (int i = 0; i < sp; i++)
            DM?.AddCardByNameContains("Song");
        if (sp > 0) effects.AdjustFirstValue(EffectController.EffectId.SongPreparing, -sp);
        int primary = (effects != null) ? Mathf.RoundToInt(effects.Total(EffectController.EffectId.PrimaryColor)) : 0;
        for (int i = 0; i < primary; i++)
            DM?.AddRandomCardToHand();
        int bow = (effects != null) ? Mathf.RoundToInt(effects.Total(EffectController.EffectId.MasterOfBow)) : 0;
        for (int i = 0; i < bow; i++)
        DM?.AddCardByNameContains("Shot", forcedCost: 0);
        int NextTurnEnergy = Mathf.RoundToInt(effects.Total(EffectController.EffectId.NextTurnSlot));
        actionBarManager.turnExtraSlot += NextTurnEnergy;
        effects.Remove(EffectController.EffectId.NextTurnSlot);
        ApplyBurnIfAny();
    }

    public void OnTurnEnd()
    {
        effects?.TickTurn();
        if (performing)
        {
            SongDuration--;
            if (SongDuration <= 0)
            {
                performing = false;
            }
        }
    }

    private void ApplyBurnIfAny()
    {
        if (effects == null || health == null) return;
        if (!effects.Has(EffectController.EffectId.Burn)) return;

        int burnDamage = Mathf.RoundToInt(effects.Total(EffectController.EffectId.Burn));
        if (burnDamage > 0)
            health.TakeDotDamage(burnDamage);

        if (effects.Has(EffectController.EffectId.Ignite))
        {
            effects.AdjustFirstValue(EffectController.EffectId.Burn, -1);
        }
        else
        {
            effects.Remove(EffectController.EffectId.Burn);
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
    public void TakeDamage(int amount, GameObject attacker = null)
    {
        WaterGuardian guardian = null;
        foreach (var summon in summons)
        {
            guardian = summon as WaterGuardian;
            if (guardian != null) break;
        }
        if (guardian != null)
        {
            guardian.TakeDamage(amount);
            return;
        }

        if (health != null) health.TakeDamage(amount, attacker);
    }

    public void GainGuard(int amount)
    {
        if (health != null) health.GainGuard(amount);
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

    public void AdjustTimeLine(float percentage, bool isNextTurn = false)
    {
        if (timeLineManager == null) return;

        int index = timeLineManager.iconOwners.IndexOf(gameObject);
        if (index != -1)
        {
            timeLineManager.AdvanceIcon(timeLineManager.icons[index], percentage, isNextTurn);
        }
    }
}

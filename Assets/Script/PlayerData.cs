using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;


public enum BuffStackType
{
    StackValue,
    ExtendDuration
}
public enum SongType
{
    WindSong,
    FireSong,
    WaterSong
}

public class PlayerData : MonoBehaviour
{
    public float speed = 125f;
    public int MaxHP = 20;
    public int CurrentHP = 20;
    public int Guard;
    public bool performing;
    public int SongDuration, preparing;
    public bool shouldExitSpecialDeck;
    public bool FireEnchant;
    public Slider Hpbar;
    public DeckManager DM;
    public ActionBarManager actionBarManager;
    public TimeLineManager timeLineManager;
    public RectTransform rectTransform;
    /// <summary>
    /// key 效果名 value 效果量 duration 持續回合 type 疊加類型
    /// </summary>
    public Dictionary<string, List<(float value, int duration, BuffStackType type)>> Effects = new Dictionary<string, List<(float value, int duration, BuffStackType type)>>();
    public List<SummonData> summons = new List<SummonData>();

    void Start()
    {
        Hpbar.maxValue = MaxHP;
        CurrentHP = MaxHP;
        Hpbar.value = CurrentHP;
        DM = FindAnyObjectByType<DeckManager>();
        actionBarManager = FindAnyObjectByType<ActionBarManager>();
    }
    void Update()
    {
        if (Input.GetKeyDown("s"))
        {
            ApplyEffect("Strength", 6, -1, BuffStackType.StackValue);
            Debug.Log("Strength total = " + GetEffectTotal("Strength"));
        }
    }

    public void ApplyEffect(string effectType, float value, int duration = -1, BuffStackType stackType = BuffStackType.StackValue)
    {
        if (!Effects.ContainsKey(effectType))
            Effects[effectType] = new List<(float, int, BuffStackType)>();

        if (stackType == BuffStackType.ExtendDuration)
        {
            if (Effects[effectType].Count > 0)
            {
                // 延長第一層的時間
                var first = Effects[effectType][0];
                int newDuration = first.duration + duration;
                Effects[effectType][0] = (first.value, newDuration, first.type);
            }
            else
            {
                Effects[effectType].Add((value, duration, stackType));
            }
        }
        else
        {
            // StackValue：永遠新建一層
            Effects[effectType].Add((value, duration, stackType));
        }

        ApplyEffect(effectType);
    }

    public void RemoveBuff(string buffType)
    {
        if (Effects.ContainsKey(buffType))
        {
            Effects.Remove(buffType);
            ApplyEffect(buffType); // 更新效果
        }
    }

    private void ApplyEffect(string buffType)
    {
        float totalValue = 0f;
        if (Effects.TryGetValue(buffType, out var list))
        {
            for (int i = 0; i < list.Count; i++)
                totalValue += list[i].value;
        }

        switch (buffType)
        {
            case "Speed":
                SpeedChange(totalValue);
                break;
            case "ActionSlot":
                if (actionBarManager != null)
                    actionBarManager.ExtraSlot = Mathf.Max(0, (int)totalValue);
                break;
            case "Strength":
                break;
            case "Preparing":
                break;
            case "Burn":
                break;
            case "Ignite":
                break;
            case "FireEnchant":
                FireEnchant = true;
                break;
            //虛弱 造成傷害減少25%
            case "Weak":
                break;
            //易碎 受到傷害增加25%
            case "Fragile":
                break;
            //碎甲 獲得的格檔減少25%    
            case "ArmorBreak":
                break;
            //弱點 每層使受到傷害固定增加2    
            case "WeakPoint":
                break;
            case "MasterOfBow":
                break;
            case "PrimaryColor":
                break;              
        }
    }

    private void SpeedChange(float totalSpeed)
    {
        if (timeLineManager != null)
        {
            int index = timeLineManager.iconOwners.IndexOf(gameObject);
            if (index != -1)
            {
                timeLineManager.speeds[index] = speed + totalSpeed;
            }
        }
    }

    public void TakeDamage(int amount)
    {
        int finalDamage = amount;

        if (Effects.ContainsKey("Fragile"))
        {
            finalDamage = Mathf.RoundToInt(finalDamage * 1.25f);
        }

        if (Effects.ContainsKey("WeakPoint"))
        {
            int weakStacks = (int)GetEffectTotal("WeakPoint");
            finalDamage += weakStacks * 2;
        }
        WaterGuardian guardian = null;
        foreach (var summon in summons)
        {
            guardian = summon as WaterGuardian;
            if (guardian != null)
                break;
        }

        if (guardian != null)
        {
            guardian.TakeDamage(finalDamage);
            return;
        }

        if (Guard - finalDamage >= 0)
        {
            Guard -= finalDamage;
        }
        else
        {
            int overDamage = finalDamage - Guard;
            Guard = 0;
            CurrentHP -= overDamage;
            if (CurrentHP < 0) CurrentHP = 0;
        }

        updateHpUi();
    }

    public void GainGuard(int amount)
    {
        if (Effects.ContainsKey("ArmorBreak"))
        {
            int modNum = (int)MathF.Round(amount * 0.75f);
            Guard += modNum;
        }
        else
        {
            Guard += amount;
        }
    }
    public float GetEffectTotal(string key)
    {
        if (!Effects.TryGetValue(key, out var list) || list == null || list.Count == 0)
            return 0f;
        float sum = 0f;
        for (int i = 0; i < list.Count; i++)
            sum += list[i].value;
        return sum;
    }


    public void TurnAddCard(int amount)
    {
        DM.extraTurnDraw += amount;
    }

    public void AddCard(int amount)
    {
        DM.extraDraw += amount;
    }

    public void Performing(int duration, string deckType, GameObject usedCard, SongType songType)
    {
        performing = true;
        SongDuration = duration;
        DM.EnterSpecialDeck(deckType, usedCard);
    }

    public void BurnDamageCount()
    {
        if (!Effects.ContainsKey("Burn"))
        {
            return;
        }
        
        float burnDamage = Effects["Burn"].Sum(a=>a.value);
        CurrentHP = CurrentHP - (int)burnDamage;
        if (Effects.ContainsKey("Ignite"))
        {
            Effects["Burn"][0] = (Effects["Burn"][0].value - 1, Effects["Burn"][0].duration, Effects["Burn"][0].type);
        }
        else
        {
            Effects.Remove("Burn");
        }
    }
    public void EffectTurnCountDown()
    {
        var touchedKeys = new HashSet<string>(Effects.Keys);

        var keys = new List<string>(Effects.Keys);
        foreach (var key in keys)
        {
            var list = Effects[key];
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var (value, duration, type) = list[i];
                if (duration < 0)
                    continue;

                duration--;
                if (duration <= 0)
                {
                    list.RemoveAt(i);
                    continue;
                }

                list[i] = (value, duration, type);
            }

            if (list.Count == 0)
                Effects.Remove(key);
        }

        foreach (var key in touchedKeys)
            ApplyEffect(key);

        if (performing)
        {
            SongDuration--;
            if (SongDuration <= 0)
            {
                performing = false;
                shouldExitSpecialDeck = true;
            }
        }    
    }

    public void AddSummon(SummonData summonData)
    {
        summons.Add(summonData);
        summonData.owner = this;
    }
    public void RemoveSummon(SummonData summonData)
    {
        if(summons.Contains(summonData))
        summons.Remove(summonData);
    }
    public void updateHpUi()
    {
        Hpbar.value = CurrentHP;
    }

    public void AdjustTimeLine(float percentage, bool isNextTurn = false)
    {
        if (timeLineManager != null)
        {
            int index = timeLineManager.iconOwners.IndexOf(gameObject);
            if (index != -1)
            {
                timeLineManager.AdvanceIcon(timeLineManager.icons[index], percentage, isNextTurn);
            }
        }
    }
}
using UnityEngine;
using System.Collections.Generic;

public class DiceManager : MonoBehaviour
{
    /// <summary>
    /// 骰面資訊
    /// </summary>
    [System.Serializable]
    public class DiceFace
    {
        public FaceName faceName;
        public int point;
        public List<enchant> enchants = new List<enchant>();

    }
    /// <summary>
    /// 骰面名稱
    /// </summary>
    public enum FaceName
    {
        Up, Down,
        Left, Right,
        Front, Back
    }
    /// <summary>
    /// 付魔
    /// </summary>
    public class enchant
    {
        public EffectController.EffectId effectId;
        public float value;
        public int duration;
        public BuffStackType stackType = BuffStackType.StackValue;
        public EffectTarget target = EffectTarget.Self;
        /// <summary>適用範圍：戰鬥擲到時觸發，或地圖擲到（且有用到這顆）時觸發。</summary>
        public EnchantScope scope = EnchantScope.Battle;
        /// <summary>地圖附魔的效果指令（例：gold:+10、hp:+5、steps:+1；M4 擴充為完整效果指令）。</summary>
        public string mapCommand;
    }
    public enum EnchantScope { Battle, Map }
    public enum EffectTarget
    {
        Self,
        Enemy_All
    }
    /// <summary>
    /// 骰面列表
    /// </summary>
    public List<DiceFace> FaceInDice = new List<DiceFace>();
    public ActionBarManager ABM;
    public List<DiceFace> lastRollFaces = new();
    public int rollTimes;
    public int totalPoint;
    
    void Awake()
    {
        // 冒險中：使用冒險存檔裡的骰子（地圖與戰鬥共用同一顆，骰面強化會保留）
        if (RunManager.Active)
        {
            FaceInDice = RunManager.Instance.State.dice;
            return;
        }
        if(FaceInDice.Count>0)
        {
            DefaultDice();
        }
    }
    void Start()
    {

        rollTimes = 3;
        if (ABM == null)
        {
            ABM = FindAnyObjectByType<ActionBarManager>();
        }
        // for (int i = 0; i< 6;i++)
        // {
        //     RandomPointChange(5);
        //     AddEnchantToRandomFace(
        //     EffectController.EffectId.Strength, 1, 1, BuffStackType.StackValue , EffectTarget.Enemy_All);
        // }
    }

    // Update is called once per frame
    void Update()
    {

    }
    public void Roll()
    {
        totalPoint = 0;
        lastRollFaces.Clear();
        for (int i = 0; i < rollTimes; i++)
        {
            int idx = Random.Range(0, FaceInDice.Count);
            DiceFace currentRolledface = FaceInDice[idx];
            lastRollFaces.Add(currentRolledface);
            totalPoint += FaceInDice[idx].point;
            ApplyEnchantEffect(currentRolledface);
            Debug.Log("current rolled face is" + currentRolledface.faceName);
        }
        var ec = ABM.p.GetComponent<EffectController>();
        int extraSlot = Mathf.RoundToInt(ec.Total(EffectController.EffectId.ActionSlot));
        ABM.MaxSlot = totalPoint+extraSlot;
    }
    public void PointChange(FaceName faceName, int point)
    {
        var face = FaceInDice.Find(face => face.faceName == faceName);
        face.point += point;
    }
    public void RandomPointChange(int point)
    {
        int i = Random.Range(0, FaceInDice.Count);
        FaceInDice[i].point += point;
    }
    private void ApplyEnchantEffect(DiceFace face)
    {
        if (ABM == null || ABM.p == null) return;

        for (int i = 0; i < face.enchants.Count; i++)
        {
            var en = face.enchants[i];
            if (en.scope != EnchantScope.Battle) continue;   // 地圖附魔在戰鬥中不觸發

            if (en.target == EffectTarget.Self)
            {
                var ec = ABM.p.GetComponent<EffectController>();
                if (ec != null)
                    ec.Apply(en.effectId, en.value, en.duration, en.stackType);
            }
            else if (en.target == EffectTarget.Enemy_All)
            {
                var enemies = CardAction.EnemySelector.GetAllEnemies();
                for (int k = 0; k < enemies.Count; k++)
                {
                    var enemy = enemies[k];
                    if (enemy == null) continue;

                    var ec = enemy.GetComponent<EffectController>();
                    if (ec != null)
                        ec.Apply(en.effectId, en.value, en.duration, en.stackType);
                }
            }
        }
    }
    public bool AddEnchantToFace(FaceName faceName, EffectController.EffectId effectId, float value, int duration,
    BuffStackType stackType = BuffStackType.StackValue, EffectTarget target = EffectTarget.Self)
    {
        var face = FaceInDice.Find(f => f.faceName == faceName);
        if (face == null) return false;

        face.enchants.Add(new enchant
        {
            effectId = effectId,
            value = value,
            duration = duration,
            stackType = stackType,
            target = target
        });
        return true;
    }
    public bool AddEnchantToRandomFace(
    EffectController.EffectId effectId, float value, int duration,
    BuffStackType stackType = BuffStackType.StackValue, EffectTarget target = EffectTarget.Self)
    {
        int i = Random.Range(0, FaceInDice.Count);
        var faceName = FaceInDice[i].faceName;
        Debug.Log("face " + faceName + " get enchated");
        return AddEnchantToFace(faceName, effectId, value, duration, stackType, target);
    }
    public void DefaultDice()
    {
        FaceInDice = new List<DiceFace>
        {
            new DiceFace{ faceName = FaceName.Up,    point = 1 },
            new DiceFace{ faceName = FaceName.Down,    point = 1 },
            new DiceFace{ faceName = FaceName.Right,    point = 1 },
            new DiceFace{ faceName = FaceName.Left,    point = 1 },
            new DiceFace{ faceName = FaceName.Front,    point = 1 },
            new DiceFace{ faceName = FaceName.Back,    point = 1 },
        };
    }
}

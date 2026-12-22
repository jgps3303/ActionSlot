using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections;

public class CardAction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public int sortIndex;

    private CanvasGroup canvasGroup;
    public CardData cardData;
    public ActionBarManager actionBarManager;

    private bool isDragging;
    private bool hasPlay = false;
    public bool playTwice = false;
    private int cachedRealCost;

    void Awake()
    {
        actionBarManager = FindAnyObjectByType<ActionBarManager>();
    }

    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    public void Initialize()
    {
        canvasGroup.blocksRaycasts = true;
    }

    // ---------- 滑鼠懸停放大 ----------
    private bool isHovered;
    private int siblingBeforeHover;
    /// <summary>目前滑鼠停留的手牌（時間軸預覽用）。</summary>
    public static CardAction Hovered { get; private set; }
    private Tween scaleTween;   // 只控制縮放；不能用 transform.DOKill()，會連手牌排列的移動動畫一起停掉

    public bool IsHovered => isHovered;
    const float HoverScale = 1.5f;
    private Tween liftTween;
    /// <summary>手牌排列（DeckManager.RefreshHand）給的目標 X 與移動動畫。</summary>
    [System.NonSerialized] public float handX;
    [System.NonSerialized] public Tween moveTween;

    /// <summary>放大後要往上抬多少，才不會超出畫面底部（留 8 像素邊）。</summary>
    public static float HoverLift(float handY, float canvasHeight)
    {
        float bottom = handY - CardView.Height * HoverScale / 2f;
        return Mathf.Max(0f, (-canvasHeight / 2f + 8f) - bottom);
    }

    /// <summary>懸停時抬高、結束時放回手牌高度（只動 Y，不影響手牌排列的 X）。</summary>
    private void LiftTo(bool up, float duration)
    {
        var dm = DeckManager.Instance;
        if (dm == null || transform.parent != dm.transform) return;   // 只處理在手牌裡的卡
        dm.GetHandZone(out _, out _, out float handY);
        float y = handY + (up ? HoverLift(handY, dm.HandCanvasHeight) : 0f);
        liftTween?.Kill();
        var rt = (RectTransform)transform;
        // 手牌排列動畫還在跑：換成同一個目標 X、新的 Y，免得舊動畫把卡停在錯的高度
        if (moveTween != null && moveTween.IsActive() && moveTween.IsPlaying())
        {
            moveTween.Kill();
            moveTween = rt.DOAnchorPos(new Vector2(handX, y), 0.2f).SetEase(Ease.OutQuad);
            return;
        }
        if (duration <= 0f) { rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y); liftTween = null; }
        else liftTween = rt.DOAnchorPosY(y, duration);
    }

    private void ScaleTo(float scale, float duration)
    {
        scaleTween?.Kill();
        if (duration <= 0f) { transform.localScale = Vector3.one * scale; scaleTween = null; }
        else scaleTween = transform.DOScale(scale, duration);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isDragging || isHovered) return;
        if (actionBarManager != null && actionBarManager.TargetingCard == this) return;
        isHovered = true;
        Hovered = this;
        siblingBeforeHover = transform.GetSiblingIndex();
        ScaleTo(HoverScale, 0.05f);               // 會先停掉還在播的縮放，避免舊動畫蓋掉新狀態
        LiftTo(true, 0.05f);                      // 放大後底部不超出畫面
        transform.SetAsLastSibling();             // 放大時蓋在其他卡上面
        SetOnTop(true);                           // 也蓋過 HUD（血條等在 Hand 之後畫）
        CardKeywordTips.Show(this);               // 卡旁的關鍵字說明（鍊金元素、詞條）
    }

    void OnDisable() => CardKeywordTips.Hide(this);

    private Canvas topCanvas;
    /// <summary>懸停時用子 Canvas 提高排序，讓放大的卡蓋過整個畫面的 UI；結束懸停就關掉。</summary>
    private void SetOnTop(bool on)
    {
        if (topCanvas == null)
        {
            if (!on) return;
            var root = transform.parent != null ? transform.parent.GetComponentInParent<Canvas>() : null;
            if (root == null) return;
            topCanvas = gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();   // 子 Canvas 要自己的 raycaster 才點得到
        }
        topCanvas.overrideSorting = on;
        if (on)   // 排序值要在 overrideSorting 打開後才設，不然會被重置成 0（＝跟根畫布同層，反而畫在背景後面）
        {
            var rc = topCanvas.rootCanvas;
            topCanvas.sortingLayerID = rc.sortingLayerID;
            topCanvas.sortingOrder = rc.sortingOrder + 50;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isDragging) return;
        EndHover();
    }

    /// <summary>結束懸停：縮回原尺寸、還原原本的前後順序。
    /// 點擊後卡會關掉 raycast 而收不到 Exit，所以點擊時也要主動呼叫。</summary>
    private void EndHover()
    {
        if (!isHovered) return;
        isHovered = false;
        if (Hovered == this) Hovered = null;
        CardKeywordTips.Hide(this);
        SetOnTop(false);
        ScaleTo(1f, 0f);
        LiftTo(false, 0f);
        if (transform.parent != null)
            transform.SetSiblingIndex(Mathf.Clamp(siblingBeforeHover, 0, transform.parent.childCount - 1));
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (actionBarManager.IsExecuting) return;
        // 另一張卡正在指定目標 → 先選完或取消
        if (actionBarManager.IsTargeting) return;
        // 選棄牌期間，點卡是選擇棄牌，不是入槽
        if (DeckManager.Instance != null && DeckManager.Instance.IsSelectingThrow) return;
        // 已在行動槽：再點一次＝取消（移回手牌）
        if (actionBarManager.ActionSlot.Contains(this))
        {
            actionBarManager.RemoveFromSlot(this);
            return;
        }
        int realCost = actionBarManager.GetCardCost(cardData);
        if (actionBarManager.CurrentSlot + realCost > actionBarManager.TotalSlot)
        {
            Debug.Log("Action Bar Full");
            return;
        }
        if (cardData.cardTarget == CardTarget.ENEMY && EnemySelector.GetAllEnemies().Count == 0) return;
        if (cardData.cardTarget == CardTarget.ALLY && SummonSelector.GetAllSummons().Count == 0)
        {
            Debug.Log("沒有可指定的召喚物");
            return;
        }
        cachedRealCost = realCost;
        EndHover();
        canvasGroup.blocksRaycasts = false;
        if (cardData.cardTarget == CardTarget.ENEMY)
        {
            var enemies = EnemySelector.GetAllEnemies();
            if (enemies.Count == 1)
            {
                UseCard(enemies[0], realCost);
            }
            else if (enemies.Count > 1)
            {
                StartCoroutine(WaitForEnemySelection());
            }
        }
        else if (cardData.cardTarget == CardTarget.ALL_ENEMY)
        {
            UseCard(null, realCost);
        }
        else if (cardData.cardTarget == CardTarget.ALLY)
        {
            var summons = SummonSelector.GetAllSummons();
            if (summons.Count == 1)
            {
                UseCard(summons[0]);
            }
            else if (summons.Count > 1)
            {
                StartCoroutine(WaitForSummonSelection());
            }
        }
        else
        {
            actionBarManager.AddToActionSlot(this);
        }
    }

    public void ResetInitialEffect()
    {
        cardData.ResetInitialEffect(actionBarManager.p, null);
    }

    public void SetCardData(CardData data)
    {
        cardData = data;
    }

    public void resetCanvasGroup()
    {
        canvasGroup.blocksRaycasts = true;
    }

    public void action(PlayerData p, EnemyManager e)
    {
        cardData.Use(p, e);
    }

    public static class EnemySelector
    {
        public static List<EnemyManager> GetAllEnemies()
        {
            EnemyManager[] allEnemies = FindObjectsByType<EnemyManager>(FindObjectsSortMode.None);
            return new List<EnemyManager>(allEnemies);
        }
    }
    public static class SummonSelector
    {
        public static List<SummonData> GetAllSummons()
        {
            SummonData[] all = FindObjectsByType<SummonData>(FindObjectsSortMode.None);
            return new List<SummonData>(all);
        }
    }

    private IEnumerator WaitForEnemySelection()
    {
        bool selected = false;
        EnemyManager selectedEnemy = null;
        BeginTargeting();

        while (!selected)
        {
            if (CancelPressed()) { CancelTargeting(); yield break; }
            if (Input.GetMouseButtonDown(0))
            {
                PointerEventData pointerData = new PointerEventData(EventSystem.current)
                {
                    position = Input.mousePosition
                };

                List<RaycastResult> results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointerData, results);

                foreach (var result in results)
                {
                    GameObject go = result.gameObject;
                    if (go.CompareTag("Enemy"))
                    {
                        EnemyManager enemyManager = go.GetComponent<EnemyManager>();
                        if (enemyManager != null)
                        {
                            selectedEnemy = enemyManager;
                            selected = true;
                            break;
                        }
                    }
                }
            }
            yield return null;
        }

        EndTargeting();
        UseCard(selectedEnemy, cachedRealCost);
    }

    // ---------- 指定目標狀態 ----------
    // 選目標期間：其他卡、確認鈕不可操作；右鍵或 Esc 取消（卡回到手牌、不扣行動槽）。
    private void BeginTargeting()
    {
        actionBarManager.TargetingCard = this;
        ScaleTo(1.2f, 0.1f);
        // 提示：上方文字 + 可選目標閃爍黃框
        var targets = new List<Component>();
        if (cardData.cardTarget == CardTarget.ALLY) targets.AddRange(SummonSelector.GetAllSummons());
        else targets.AddRange(EnemySelector.GetAllEnemies());
        CardView.ShowTargeting(transform, targets);
    }

    private void EndTargeting()
    {
        if (actionBarManager.TargetingCard == this) actionBarManager.TargetingCard = null;
        ScaleTo(1f, 0.1f);
        CardView.HideTargeting();
    }

    private void CancelTargeting()
    {
        EndTargeting();
        canvasGroup.blocksRaycasts = true;
    }

    private static bool CancelPressed() => Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape);

    void OnDestroy()
    {
        CardKeywordTips.Hide(this);
        // 選目標中被銷毀（例如回合被強制結束）時，別讓其他卡永遠被鎖住
        if (actionBarManager != null && actionBarManager.TargetingCard == this)
        {
            actionBarManager.TargetingCard = null;
            CardView.HideTargeting();
        }
    }
    private IEnumerator WaitForSummonSelection()
    {
        bool selected = false;
        SummonData selectedSummon = null;
        BeginTargeting();

        while (!selected)
        {
            if (CancelPressed()) { CancelTargeting(); yield break; }
            if (Input.GetMouseButtonDown(0))
            {
                PointerEventData pointerData = new PointerEventData(EventSystem.current)
                {
                    position = Input.mousePosition
                };
                List<RaycastResult> results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointerData, results);

                foreach (var result in results)
                {
                    GameObject go = result.gameObject;
                    if (go.CompareTag("Summon"))
                    {
                        selectedSummon = go.GetComponentInParent<SummonData>();
                        if (selectedSummon != null)
                        {
                            selected = true;
                            break;
                        }
                    }
                }
            }
            yield return null;
        }
        EndTargeting();
        UseCard(selectedSummon);
    }

    private void UseCard(EnemyManager enemy, int realCost)
    {
        actionBarManager.AddToActionSlot(this, enemy);

        if (cardData.cardTarget == CardTarget.ENEMY)
        {
            actionBarManager.SetEnemyTarget(this, enemy);
        }
        else if (cardData.cardTarget == CardTarget.ALL_ENEMY)
        {
            actionBarManager.SetEnemyTarget(this, null);
        }
    }
    private void UseCard(SummonData summon)
    {
        actionBarManager.AddToActionSlot(this);

        actionBarManager.SetSummonTarget(this, summon);
    }

    public IEnumerator PlayCard(PlayerData p, EnemyManager e, SummonData s)
    {
        if (hasPlay & !playTwice) yield break;
        hasPlay = true;
        if (cardData.cardType == CardType.ATTACK && cardData.baseAttackTime > 1)
        {
            if (cardData.cardTarget == CardTarget.ALL_ENEMY)
            {
                cardData.Use(p, null);
            }
            else
            {
                // 單體多段：火附魔每張卡上一次（與 Use() 一致），之後逐段單次命中
                cardData.ApplyFireEnchant(p, e);
                for (int i = 0; i < cardData.baseAttackTime; i++)
                {
                    cardData.ApplyHit(p, e);
                    yield return new WaitForSeconds(0.2f);
                }
            }
        }
        else
        {
            if (cardData.cardTarget == CardTarget.ALLY)
                cardData.UseS(p, s);
            else
                cardData.Use(p, e);
        }
        cardData.ResetInitialEffect(p, e);
        if (cardData.actionType == ActionType.CONSUMABLE || cardData.cardType == CardType.POWER)
        {
            var dm = p?.DM;
            if (dm != null)
            {
                dm.currentDeck.hand.Remove(gameObject);
                dm.consumable.Add(gameObject);
            }
            gameObject.SetActive(false);
        }
        else if (cardData.specialType == SpecialType.BOUNCE)
        {
            // 回到抽牌堆頂（下次抽牌必抽到）
            p?.DM?.Bounce(gameObject);
        }
        Debug.Log("animation End");
    }
}

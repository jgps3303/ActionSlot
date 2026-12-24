# Bard（ActionBarGame）— Unity 跑條回合制卡牌遊戲

> 本檔是專案地圖，供每個 session 免考古直接上工。事實過時就修（先備份，見
> `~/.claude/docs/maintenance-protocol.md`）。全域行為守則在 `~/.claude/CLAUDE.md`。

## 一句話玩法

時間軸上所有單位（玩家/敵人/召喚物）依速度累積進度，先到終點者獲得回合；
玩家回合擲骰決定能量（槽位數），把手牌放入行動槽，按放入順序依序結算。

## 環境事實（2026-07-05 驗證）

- Unity 版本：**6000.3.19f1**，安裝於 `D:\unity\6000.3.19f1`（使用者重裝過）。
- **編譯檢查可用**：改完 C# 後跑
  `dotnet build Assembly-CSharp.csproj -v q --nologo`，
  只看 error 數（0 = 過），warning 可忽略。這是每次改碼後的必跑驗收。
  若再度報 CS0006 指向不存在路徑 = 編輯器又被移動，回報使用者並退回
  read-back + grep 呼叫端 + 請使用者看 Unity Console 的替代驗收。
- 無測試、無 CI。DOTween 在 `Assets/Plugins/Demigiant/`。
- **Unity MCP（2026-12-22 裝好）**：`ai-game-developer`（http://localhost:28252，需 Unity 開著）。可用 `csharp-exec` 開場景/進 Play、
  用 `Camera.main` Render 到 RenderTexture 存 PNG 再 Read 來看畫面。**Unity 不在前景時 Play mode 不會前進**（卡在第 2 幀）：
  進 Play 後先跑 `Application.runInBackground = true;`。
  用 MCP 代打出牌時，`AddToActionSlot(card, enemy)` 之後還要 `SetEnemyTarget(card, enemy)`（目標存在另一張表），漏了＝卡被打出但沒傷害，不是 bug。
  剛用 `CreateCardInstance` 生成的手牌**同一幀不能入槽**（CardAction 還沒 Start，`AddToActionSlot` 會 NullReference）：分兩次呼叫。測試用改場景欄位後要 `OpenScene` 重開還原，別存檔。
  **Play 中改 C# 會觸發重編譯，元件裡不序列化的狀態（Dictionary、協程）會消失，測出來的結果全是假的**：改完先停 Play、等編譯完再進 Play 測（2026-12-24）。
- `.gitignore` 已忽略 Library/Temp/Logs/csproj/sln；`.meta` 檔保留（要跟著進 git）。

## 核心迴圈（讀碼入口）

1. `Assets/Script/Battle/TimeLineManager.cs` — 時間軸主迴圈。`Update()` 推進所有
   icon 進度，進度 ≥1 → `StartTurn()`（全場暫停）。玩家回合結束走
   `PlayerActionCoroutine()`；敵人走 `EnemyActionCoroutine()`；召喚物 `TurnStart()` 後立即結束。
   單位資料在 `entries`（TimelineEntry：owner/icon/progress/nextOffset）；`AdvanceOwner()` 推/拉條，
   nextOffset 影響下一回合起點。每幀推進不超過「最近一位到達所需時間」，同時到達依 `CompareArrival` 排序。
2. `Assets/Script/Battle/DiceManager.cs` — 玩家回合開始 `Roll()` 擲 3 次骰，
   `totalPoint` + ActionSlot 效果 = 本回合 `ABM.MaxSlot`（能量）。骰面可附魔
   （enchant），擲中即對自己或全體敵人上效果。
3. `Assets/Script/Battle/ActionBarManager.cs` — 行動槽。玩家點卡入 `ActionSlot`
   （佔 cost 格），`TimeLineManager.Accept()` 後 `ExecuteActionsSequentially()`
   按順序打出。含首張（isPrelude）/末張（finaleCard→isFinale）位置效果、
   Forge 臨時升級、`GetCardCost()` 特例（TidalSlash）。
4. `Assets/Script/Card/CardAction.cs` — 手牌的 MonoBehaviour。點擊 → 選目標
   （單敵直接選、多敵進 `WaitForEnemySelection` coroutine）→ 入槽。
   `PlayCard()` 是實際結算；CONSUMABLE/POWER 用後移入 `DM.consumable` 並 SetActive(false)。
5. `Assets/Script/Player/DeckManager.cs` — 抽牌/洗牌/棄牌 UI/Bounce（回牌庫頂）。
   每回合抽 `5 + extraTurnDraw + extraDraw`（`StartTurn()`）。`forcedTop` 是強制置頂的下張抽牌。
6. `Assets/Script/Effect/EffectController.cs` — 通用 buff 系統：`EffectId` enum +
   疊加與衰減規則統一登記在 `Assets/Script/Effect/EffectDefs.cs`（呼叫端的 stack 參數已不生效）。
   玩家/敵人/召喚物身上各掛一個。
7. `Assets/Script/Battle/Health.cs` — HP/Guard 結算，含 Fragile(×1.25)、
   WeakPoint(+2/層)、ArmorBreak(護甲×0.75)、FireArmor（反灼傷攻擊者）。

## 重要慣例與資料流（改碼前必知）

- **牌堆存 CardData、手牌是 GameObject**（2026-11-15 改）：`DeckState.drawPile/throwPile/forcedTop`
  裝的是卡牌資料，抽牌時生成手牌物件並掛上同一份資料，回合結束資料進棄牌堆（升級、佔用格數修改會保留）。
  臨時升級（鍛造）在 `DeckManager.Discard/Bounce` 時以整份快照還原（`CardData.ResetTempUpgrade`）。
  `[虛無]`（`CardTag.Ethereal`）回合結束不進棄牌堆。
- **三處字串必須一致**：卡牌類別的 `cardName` == CardFactory 註冊 key ==
  prefab 名（`Assets/Resources/Prefab/Card/` 底下，`CardPrefabDB.Build()` 用
  prefab.name 建索引，prefab 上的 `CardDisplay.cardName` 也要同名）。漏一處 = runtime 找不到牌。
  **目前所有手牌一律用暫代卡面**（`Assets/Script/Card/CardView.cs`，純色+文字，執行時生成，2026-11-25 使用者決定），
  卡牌 prefab 只在 MainDeck 當「卡名標識」用；DeckManager 的 `deckByName` 可直接用卡名配牌組。
- 冒險流程（M1，2026-11-25）：`Map` 場景（程式生成 UI，`Assets/Script/Run/MapScreen.cs`）↔ `SampleScene`（戰鬥）。
  `RunManager`（跨場景）持有 `RunState`；戰鬥場景在 `RunManager.Active` 時從冒險取牌組（`BuildBattleDeck` 新複本）、
  HP、骰子，敵人由 `EncounterSpawner` 依 `Encounters.csv`/`Enemies.csv` 生成；**直接開戰鬥場景＝沿用測試設定**。
  規劃見 `MAP_PLAN.md`。
  **切場景一律用 `SceneFader.Load(scene)`**（2026-12-23）：首次進戰鬥有約 0.6 秒卡頓（場景載入 GC＋首次 JIT），靠淡出黑幕遮住，不要直接 `SceneManager.LoadScene`。
- 開頭畫面（2026-12-24）：`Title` 場景＝build index 0（場景檔只有一個掛 `Assets/Script/Run/TitleScreen.cs` 的空物件）。
  紙雕酒館分層圖在 `Resources/Title/`（`tavern_*.png`＋`tavern_layout.json`：每層裁切位置、場景重點的畫面座標），
  原始場景 `tools/papercraft/tavern_scene.js`（`?layer=` 分層、黑白底兩張算透明度）。選職業 → `RunManager.NewRun(deckId)` → `SceneFader.Load(Map)`；
  音效是 `TitleAudio.cs` 程式合成的暫代。新增職業：`TitleScreen.Classes` 加一筆＋Text.csv 的 `title.class.*`。
- 場景結構（2026-11-25 整理）：Canvas（依螢幕縮放，參考 1920×1080）底下分 `Battlefield`（Player、敵人，**全部是 UI**）、
  `TimeLine`、`Buttons`、`Hand`（GameManager＝手牌容器，手牌生成在它底下，**不能搬出 Canvas**）、ThrowUI、confirmButton。
  測試用 HUD（`BattleHUD`）與暫代卡面都在執行時生成，不在場景裡。
  **自適應**（2026-12-22）：`BattleLayout.Apply` 開場把 CanvasScaler 設 Expand（畫布不小於 1920×1080）、把場景裡錨在中心的
  按鈕/時間軸改錨到畫面邊緣；手牌區由 `DeckManager.GetHandZone` 依畫布寬扣左右保留寬度計算、貼底。新加的戰鬥 UI 請錨在邊緣，不要錨中心。
  **HUD 風格統一用 `Assets/Script/Battle/PaperUI.cs`**（紙片 9-slice/圓章 sprite 執行時生成＋色票 Paper/Ink/Red/Green/Blue/Gold；
  `Panel/Disc/Button/InkText/LightText`），新 HUD 元件不要自己寫底色或黑描邊。
- 場景單例靠 `FindAnyObjectByType<T>()`：TimeLineManager、DeckManager、
  ActionBarManager、PlayerData 場景中必須各只有一個。
- 玩家/敵人/召喚物共用基底 `Assets/Script/Battle/Unit.cs`（Health＋EffectController＋速度＋死亡事件）。
  死亡走 `Health.Died → Unit.Die → Unit.AnyDied`，TimeLineManager 據此移除頭像、判勝負。
  傷害：攻擊方修正在 `Combat.Outgoing`，受擊方修正在 `Health.TakeDamage`。
- 玩家/敵人/召喚物的回合鉤子：`ITurnHooks.OnTurnStart/OnTurnEnd`（PlayerData 實作
  在 `Assets/Script/Player/PlayerData.cs`，處理 Burn、SongPreparing、NextTurnSlot 等）。
- 召喚物上限 `maxSummons`（初始 3，可被卡牌提高，如 WaterMelody），滿了殺最舊的；
  WaterGuardian 存在時代替玩家承傷（`PlayerData.TakeDamage`）。

## 新增一張卡牌的 checklist（2026-11-25 起：表格為準）

1. `Assets/Resources/Data/Cards.csv` 加一列（欄位見 `tools/README.md`；advance 填正數、up_cost_to 是設定值）。
2. `Assets/Resources/Data/Text.csv` 加 `card.<id>.name` / `.desc`（/ `.upgrade`）；說明用佔位符
   `{damage}{hits}{guard}{draw}{magic}{magic2}{advance}{advance2}{duration}{cost}`，遵守下方術語表。
3. 在 `Assets/Script/Card/<角色>/…/<Id>.cs` 建類別（Bard 分 Basic/Fire/Water/Wind；Alchemist 直接放；繼承 CardData，建構子只設
   `cardName` 與 `cardClass`），**只寫特殊行為**；數字一律讀 `baseMagicNumber` 等欄位，不要寫死。
   純傷害/格擋/抽牌的卡用基底 `Use()` 即可。升級數值寫在表格 up_* 欄，不用覆寫 `Upgrade()`。
4. `Assets/Script/Card/CardFactory.cs` 註冊 `{ "<Id>", ()=> new <Id>() }`。
5. 驗收：`python tools/validate_tables.py` 0 錯誤（會檢查 id↔Factory、佔位符、程式用到的欄位不可空白、術語）
   ＋ `dotnet build` 0 error。測試時把卡名加進 DeckManager 的 `deckByName`。

- 鍊金術士（2026-12-06 核心機制）：`Assets/Script/Battle/Alchemy.cs`（素材槽、練成、詞條、賢者之石）＋ `AlchemyPanel.cs`；
  卡牌 `alchemy` 欄給素材（打出後由 `ActionBarManager` 呼叫 `Alchemy.OnCardPlayed`；`A+Active+2`＝詞條＋基礎值加成）；元素/組合/詞條數值在 `AlchemyElements/Combos/Traits.csv`。
  周邊接口：戰鬥指令 `element_add/element_discard/element_base/element_trait/alchemy_base/transmute`、詞條 `on_discard`、
  遺物時機 `element_discarded/transmute`、遺物 `stat(alchemy_base_A, n)`、C# 事件 `Alchemy.Discarded/Transmuted`；遺物表 `class` 欄＝角色限定。
  冒險角色 `RunState.character` 由起始牌組決定，獎勵/商店只出該角色的卡。
  **能力卡**＝玩家身上的 EffectId，觸發寫在 `Battle/AlchemyPowers.cs`（回合開始/結束、獲得元素、練成後、攻擊被完全擋下）；
  練成選項 `TransmuteOptions`（重複／傷害倍率／回填造成傷害）、坩堝讓 `Alchemy.SlotCount` 可變（組合看最新 3 個）。94 張設計與實作紀錄在 `ALCHEMIST_CARDS.md`。
- **出牌結算中的「抽牌／選牌」都落在下回合**（2026-12-24）：結算完回合就結束、手牌全丟。卡牌「抽N張」＝`TurnAddCard`（下回合多抽）；
  戰鬥指令 `draw`/`slot` 在 `ActionBarManager.IsExecuting` 時自動改成下回合。要玩家選牌用 `BattleHUD.PickCard`（結算會等選完），
  選到的牌用 `DeckManager.QueueCreateCardToHandNextTurn` 放進下回合手牌；暫時減格數用 `CardData.costMod`。
- **敵人 AI＝表格驅動**（2026-12-24）：所有敵人掛 `Assets/Script/Enemy/ScriptedAI.cs`，招式在 `EnemyMoves.csv`（格式見 `tools/README.md`），
  指令執行與意圖文字在 `EnemyCommands.cs`、頭上意圖標籤 `EnemyIntentView.cs`。新增敵人＝Enemies.csv＋EnemyMoves.csv＋Text.csv（名稱、招式名），不用寫程式。
  每次行動完就決定下一招（意圖）；反應型條件（hp_below/alone/allies_below）在回合之間會改寫/撤回意圖。
  召喚走 `EncounterSpawner.SpawnSummon`（新單位站最前、其他滑開重排、加進時間軸）；敵人腳底對齊 `GroundY`。
  場景裡的測試敵人用 `SlimeAI`（＝ScriptedAI 讀 Slime 的招式）。**戰鬥中才生成的單位**：`EnemyManager.Start` 比 BattleHUD 的狀態列晚，舊血條要補藏（已處理）。

## 已知風險區（改這些要加倍小心）

- `TimeLineManager` 的暫停/恢復狀態機（`isPaused/hasReachedEnd/check`）：
  多處直接改布林，改壞會卡死回合流轉，而且 CLI 驗不出來——改動後一定要使用者實測。
- `CardAction.PlayCard()` 的 `hasPlay/playTwice`、多段攻擊分支：分支彼此重疊，
  改前先把現有分支行為列出來給使用者確認。
- 卡牌數值平衡是使用者的設計決定：可以指出離群值（同費傷害對照），不要擅自改數值。
- `TimeLineManager.ActionStart()` 在暫停期間**每幀**被 `Update()` 呼叫；任何「條件成立就
  StartCoroutine」的邏輯都要先消耗旗標（2026-11-14 修過 check 未歸零導致出牌流程每幀重啟）。
- **不要寫 `GetComponent<T>() ?? AddComponent<T>()` 或 `GetComponent<T>()?.X`**：編輯器中缺少的元件回傳「假 null」物件，
  `??`/`?.` 判斷不到。用 `TryGetComponent` 或 `== null`（2026-11-25 連續踩三次）。
- UI 小坑（2026-12-22）：`Text.resizeTextForBestFit` 對中文 OS 字型常誤縮到最小值，卡面說明改用 `CardView.FitDesc()` 自己量；
  子 Canvas 的 `sortingOrder` 要在 `overrideSorting = true` **之後**設，先設會被重置成 0（卡片會畫到背景後面消失）。
- **同一個 sortingOrder 的半透明 SpriteRenderer 會被 URP 2D 併成一批，顏色（透明度）跟著共用**（2026-12-24 開頭畫面踩到：
  一張淡入，另一張 alpha=0 的也一起現身）。每層給不同 order，透明時直接 `enabled = false`。
- `CardData` 基底建構子先於子類別建構子執行：**不要在基底建構子讀子類別數值**
  （原始值快照已改到 `TempUpgrade()` 生效前）。多段攻擊每段用 `ApplyHit()`，
  不要在外層迴圈再呼叫會自帶迴圈的 `ApplyEffects(p,e)`。

## 卡牌文本術語表（2026-11-14 使用者定案，新卡照此寫）

- 回合資源＝**行動槽**（「獲得1臨時行動槽」）；卡的花費＝**佔用格數**（「佔用格數-1」）。不用能量/費用/容量/消耗（`[消耗]` 專指用後移除）。
- 防禦＝**N點格擋值**；buff 數量一律用**層**（N層灼傷/易傷/弱點）。
- 卡牌一律稱**行動卡**／**此行動卡**；棄牌＝**捨棄**；時間軸＝**提前**／**推遲**（寫清楚主詞：自身/目標/所有敵人）。
- 範圍三分：**所有敵人**／**我方全體**（含玩家）／**所有召喚物**。
- 鍊金元素（2026-12-06 使用者定案）：被擠掉、或卡牌主動丟掉的元素＝**捨棄**；參與練成用掉的＝**消耗**（不算捨棄，不觸發捨棄效果）。
- 卡牌關鍵字加中括號：`[消耗][固有][前奏：…][終曲：…][演奏]`；buff 名不加括號。
- **顯示給玩家的文字一律放 Text.csv、程式用 `Loc.Get` / `Loc.Format` 取**（`Assets/Script/Loc.cs`），不要寫死在程式裡；
  Debug 訊息與 Inspector 說明不在此限。卡名請用 `CardData.DisplayName`、說明用 `Description`（即時查表，切語言會跟著變）。

## 效果與時序規則（2026-11-14 使用者定案）

- 效果分型（登記在 EffectDefs）：**持續型**（虛弱/易傷/破甲：有就生效，再給只延長回合）、
  **強度型**（力量/弱點/速度…數值相加，每筆可帶期限）、**灼傷**（疊加變痛；回合開始結算後清空，有點燃只扣1層）。
- 「N回合」以擁有者自己的回合計、無當回合保護：自己回合給自己 1 回合＝本回合結束消失；給別人＝影響對方下一次行動。
  **臨時力量＝力量帶 1 回合期限**。速度類在擁有者**回合開始**扣（作用在等待下一回合的路上）。
- 「下回合才生效」用累積效果在玩家回合開始時轉換（NextTurnSlot / NextTurnStrength / SongPreparing），衰減設 Never。
- 前奏＝行動槽第一格、終曲＝最後一格（出牌時判定）。入槽型前奏（+臨時行動槽）用 `InitialEffect`，
  在 `ActionBarManager.AddToActionSlot` 放入第一格時觸發；其餘前奏在 `Use()` 內看 `isPrelude`。
- 回合順序：開始＝灼傷 → 速度倒數 → (玩家)回合開始效果/抽牌/擲骰；結束＝回合結束倒數。召喚物行動後觸發 `PlayerData.OnSummonActed`。
- **推遲規則**（2026-11-25）：時間軸有推遲區（-delayZone～0%，預設 -50%）。**自己推遲自己**（被推的是目前行動者）可進推遲區；
  **被別人推遲最多到 0%**（原本在推遲區的不會更深，別人給的「下次行動推遲」也不會讓它進推遲區）。規則在 `TimeLineManager.ShiftProgress/ShiftNextOffset`，結算與預覽共用。
- **速度尺度**：整數，玩家基準 100；一圈總里程 10000（`TimeLineManager.LapDistance`），行動值＝10000/速度；倍速 1 時 100 行動值＝1 秒。速度修正一律寫整數（「速度+20」＝對基準快 20%）。

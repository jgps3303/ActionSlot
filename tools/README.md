# 卡牌表格與工具

表格位置：`Assets/Resources/Data/`（UTF-8 BOM，用 Excel 直接開；另存請選「CSV UTF-8（逗號分隔）」）

| 檔案 | 內容 |
|---|---|
| `Cards.csv` | 數值表，一張卡一列 |
| `Text.csv` | 文本表：`key, zh-TW, en`（key：`card.<id>.name / .desc / .upgrade`、卡面標籤 `type.*` `element.*`） |
| `CardStyle.csv` | 共用外觀：`key, color, image, note` |

> 遊戲以表格為準（CardFactory 建卡後套用）。C# 卡牌類別只寫特殊行為邏輯。

## Cards.csv 欄位

| 欄位 | 說明 |
|---|---|
| `id` | 卡牌 ID（＝類別名＝CardFactory key），英文 |
| `element` | 屬性：`basic` / `fire` / `water` / `wind` |
| `art` | 卡面圖素材路徑。**空白＝用 id 找圖**（`CardArt/<id>`）；找不到就是純色卡面。多張卡可填同一張共用 |
| `frame` `background` | 這張卡**特別**的外框／底素材。空白＝套 `CardStyle.csv`（依稀有度／類型） |
| `type` | `ATTACK` / `SKILL` / `POWER` / `MATERIAL` |
| `target` | `SELF` / `ENEMY` / `ALL_ENEMY` / `ALLY` / `ALL_ALLY` / `NONE` |
| `rarity` | `BASIC` / `NORMAL` / `RARE` / `EPIC` |
| `cost` | 佔用格數 |
| `damage` `hits` | 傷害、段數（`hits` 預設 1） |
| `guard` `draw` | 格擋值、抽牌數 |
| `magic` `magic2` | 卡牌專屬數值（例：給幾層、獲得幾點力量） |
| `advance` `advance2` | 時間軸百分比（推條/拉條）。**一律填正數**，提前或推遲由卡牌邏輯決定 |
| `duration` | 效果持續回合數（如演奏 4 回合） |
| `action` | 空白＝一般；`CONSUMABLE`＝[消耗] |
| `special` | 空白＝無；`BOUNCE`＝打出後回到抽牌堆頂 |
| `tags` | 多個用 `\|` 分隔：`Innate`（固有）、`Retain`、`Bounce`、`Ethereal`（虛無） |
| `up_cost_to` | 升級後的佔用格數（**設定成**這個值，不是加減） |
| `up_damage` … `up_duration` | 升級時**加減**多少（空白＝不變） |
| `up_tags` | 升級時加上的標記 |
| `alchemy` | 鍊金術士：打出後給的素材。`A`、`A+Active`（詞條）、`A\|B`（多個）、`Stone`（賢者之石）；元素/詞條見 `AlchemyElements.csv`、`AlchemyTraits.csv` |
| `up_alchemy` | 升級後的素材（整串取代；空白＝不變） |

## 外觀與素材路徑

卡面每一層的決定順序：**單張卡素材（Cards.csv）→ 共用樣式素材（CardStyle.csv image）→ 共用樣式顏色（CardStyle.csv color）→ 內建預設色**。
所以沒有素材時就是現在的純色卡面，有一張補一張即可。

| CardStyle.csv key | 管什麼 |
|---|---|
| `rarity.BASIC/NORMAL/RARE/EPIC` | 外框 |
| `type.ATTACK/SKILL/POWER/MATERIAL` | 底 |
| `element.basic/fire/water/wind` | 右上屬性標記（無素材時顯示 Text.csv 的 `element.*` 文字） |
| `cost` | 左上佔用格數的底 |

- `color`：`#RRGGBB` 或 `#RRGGBBAA`
- 素材路徑可填：只寫名字（卡圖在 `CardArt/`、外框/底/標記在 `CardStyle/`）、`CardArt/Fire/xxx`、
  或從 Unity 直接複製的 `Assets/Resources/CardArt/xxx.png`（會自動去掉前綴與副檔名）
- 素材必須放在 `Assets/Resources/` 底下，匯入類型設為 **Sprite**；外框建議在 Sprite Editor 設九宮格邊界

## Text.csv 佔位符

說明可用 `{damage}` `{hits}` `{guard}` `{draw}` `{magic}` `{magic2}` `{advance}` `{advance2}` `{duration}` `{cost}`，
遊戲會代入**目前數值**（升級、加成後的數字自動正確，不用另寫升級說明）。

## 多語言

- `Text.csv` 每一欄是一種語言（目前 `zh-TW`、`en`），**新增語言＝加一欄**
- 查不到或空白 → 退回 `zh-TW` → 退回程式內的預設文字，所以可以邊做邊翻
- 程式用 `Loc.Get(key)` / `Loc.Format(key, 預設, ("n", 3))` 取字；開發中按 **F9** 輪流切換語言
- 卡牌關鍵字與前奏/終曲也走 key（`keyword.*`），翻譯後的說明寫 `[Prelude: …]` 一樣會被正確排版
- 有翻譯時佔位符必須和 `zh-TW` 一致（檢查工具會抓），並顯示各語言完成度

## 敵人（Enemies.csv / EnemyMoves.csv / Encounters.csv）

- `Enemies.csv`：`id, hp, speed, ai, width, height, color`。`ai` 一律填 `ScriptedAI`（招式查 EnemyMoves.csv）；
  外觀目前是純色方塊（width/height/color），腳底對齊同一條地面線，大隻的往上長。名稱在 `Text.csv`：`enemy.<id>.name`
- `EnemyMoves.csv`：每列一招，`enemy, move, script, weight, cond, limit, repeat`
  - `script`：指令以 `;` 分隔（含逗號要用雙引號包整格）
    | 指令 | 寫法 | 說明 |
    |---|---|---|
    | attack | `attack(傷害[, 段數])` | 打玩家（吃力量/虛弱，玩家的易傷/弱點/格擋照算） |
    | guard / heal | `guard(n[, 對象])` | 對象 `self`（預設）/`allies`（其他敵人）/`all`（全體敵人） |
    | buff | `buff(效果, 值[, 回合][, 對象])` | 效果＝EffectId；持續型（虛弱/易傷…）的「值」就是回合數 |
    | debuff | `debuff(效果, 值[, 回合])` | 給玩家 |
    | advance | `advance(n[, 對象])` | 時間軸提前 n%（輪到自己時作用在下次行動） |
    | delay | `delay(n)` | 推遲玩家 n%（最多到 0%） |
    | slot_down | `slot_down(n)` | 玩家下回合行動槽 -n |
    | summon | `summon(敵人id[, 數量])` | 新單位站最前面，其他敵人滑開；場上最多 5 隻 |
  - 數值可寫範圍 `5~8`（每次行動隨機）
  - `cond` 空白＝**一般招式**，依 `weight` 權重隨機；`repeat`＝最多連用幾次（預設 2）
  - `cond` 有寫＝**條件招式**（優先於一般招式，表格順序第一個成立的），可用 `&` 串接：
    `start`（第一次行動）、`after(招式)`（上一招是它，例：架槍→衝鋒）、`hp_below(50)`（HP ≤ 50%）、
    `alone`（只剩自己）、`allies_below(n)`（其他敵人少於 n 隻）、`every(n)`（每第 n 次行動）
  - `hp_below / alone / allies_below` 是**反應型**：回合之間條件一成立，頭上的意圖立刻改成這招；條件又不成立（被補血、多了同伴）會撤回
  - `limit`＝本場最多用幾次（空白＝不限）；條件招式的 weight 填 0
  - 招式名稱在 `Text.csv`：`enemy.<id>.move.<move>`；頭上意圖（「攻 6×2・守」）與提示框由 script 自動產生
- `Encounters.csv`：`id, act, tier, enemies, weight`（enemies 以 `|` 分隔；tier：normal/elite/boss）
- 每隻敵人至少要有一個一般招式；檢查工具會驗證指令、效果名、召喚對象、條件與 after 的招式名

## 工具

```
python tools/validate_tables.py   # 改完表格必跑：0 個錯誤才算 OK（也會檢查術語表）
python tools/extract_cards.py     # 已完成任務（P1 用），保留備查；表格已存在時不會覆蓋
```

`tools/reports/extract_report.md`：抽表時需要人工確認的項目（寫死在程式裡的數字、自訂欄位對應…）。
